//
// Licensed under the MIT License.

using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Json.Nodes;

namespace KustoLoco.Core.Evaluation.BuiltIns.Impl;

// Shared helpers for the ipv6_* family, mirroring Ipv4Support. IPv6 addresses are held as a big-endian UInt128 for
// mask/compare arithmetic, exactly as Ipv4Support holds IPv4 as a uint.
//
// Both address families are accepted, because that is what ADX does: its ipv6_* functions map an IPv4 address into
// IPv6-mapped space (::ffff:a.b.c.d) rather than rejecting it, so `ipv6_lookup` matches an IPv4 source against an
// IPv6 table and vice versa. ParseIpv6Function already models the same rule, including shifting an IPv4 prefix
// length by 96 to account for the 96-bit IPv4-mapped prefix.
internal static class Ipv6Support
{
    /// Parses an IPv4 or IPv6 address to its big-endian UInt128 value, mapping IPv4 into IPv6-mapped space.
    /// <paramref name="wasIpv4"/> reports which family the text was written in, which the caller needs because an
    /// IPv4 prefix length counts from bit 96 of the mapped value.
    public static bool TryParse(string s, out UInt128 value, out bool wasIpv4)
    {
        value = default;
        wasIpv4 = false;
        if (string.IsNullOrEmpty(s) || !IPAddress.TryParse(s, out var ip))
            return false;

        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            wasIpv4 = true;
            ip = ip.MapToIPv6();
        }
        else if (ip.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return false;
        }

        var bytes = ip.GetAddressBytes(); // 16 bytes, network (big-endian) order
        UInt128 v = 0;
        foreach (var b in bytes)
            v = (v << 8) | b;
        value = v;
        return true;
    }

    /// True when <paramref name="ip"/> falls inside <paramref name="cidr"/>. Null when either side is absent or
    /// malformed, matching Ipv4Support.InRange so an unparseable row is a non-match rather than an error.
    public static bool? InRange(string ip, string cidr)
    {
        if (string.IsNullOrEmpty(ip) || string.IsNullOrEmpty(cidr)) return null;

        var slash = cidr.IndexOf('/');
        if (slash < 0) return null;
        if (!int.TryParse(cidr.Substring(slash + 1), CultureInfo.InvariantCulture, out var bits) || bits < 0) return null;

        if (!TryParse(ip, out var ipv, out _)) return null;
        if (!TryParse(cidr.Substring(0, slash), out var basev, out var baseWasIpv4)) return null;

        // An IPv4 CIDR's prefix counts the IPv4 bits, which begin at bit 96 of the IPv4-mapped value.
        if (baseWasIpv4)
        {
            if (bits > 32) return null;
            bits += 96;
        }

        if (bits > 128) return null;

        return (ipv & MaskFor(bits)) == (basev & MaskFor(bits));
    }

    public static bool? InAnyRange(string ip, JsonNode ranges)
    {
        if (string.IsNullOrEmpty(ip) || ranges is not JsonArray arr) return null;
        if (!TryParse(ip, out var ipv, out _)) return null;

        foreach (var item in arr)
        {
            var cidr = item?.ToString();
            if (string.IsNullOrEmpty(cidr)) continue;

            var slash = cidr.IndexOf('/');
            if (slash < 0)
            {
                if (TryParse(cidr, out var basev, out _) && ipv == basev) return true;
                continue;
            }

            if (!int.TryParse(cidr.Substring(slash + 1), CultureInfo.InvariantCulture, out var bits) || bits < 0)
                continue;
            if (!TryParse(cidr.Substring(0, slash), out var rangeBase, out var baseWasIpv4)) continue;
            if (baseWasIpv4)
            {
                if (bits > 32) continue;
                bits += 96;
            }
            else if (bits > 128)
            {
                continue;
            }

            var mask = MaskFor(bits);
            if ((ipv & mask) == (rangeBase & mask)) return true;
        }

        return false;
    }

    public static bool? MaskedEqual(string a, string b, long? prefixArg)
    {
        var result = Masked(a, b, prefixArg, out var av, out var bv);
        return result is null ? null : av == bv;
    }

    public static long? MaskedCompare(string a, string b, long? prefixArg)
    {
        var result = Masked(a, b, prefixArg, out var av, out var bv);
        return result is null ? null : av == bv ? 0L : av < bv ? -1L : 1L;
    }

    private static bool? Masked(string a, string b, long? prefixArg, out UInt128 av, out UInt128 bv)
    {
        av = 0;
        bv = 0;
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return null;

        var prefixA = SplitPrefix(a, out var addressA, out var hasPrefixA);
        var prefixB = SplitPrefix(b, out var addressB, out var hasPrefixB);
        if (!TryParse(addressA, out var valueA, out var addressAWasIpv4) ||
            !TryParse(addressB, out var valueB, out var addressBWasIpv4)) return null;

        if (hasPrefixA && addressAWasIpv4)
        {
            if (prefixA > 32) return null;
            prefixA += 96;
        }
        if (hasPrefixB && addressBWasIpv4)
        {
            if (prefixB > 32) return null;
            prefixB += 96;
        }

        var bits = Math.Min(Math.Min(prefixA, prefixB), prefixArg ?? 128);
        if (bits < 0 || bits > 128) return null;

        var mask = MaskFor((int)bits);
        av = valueA & mask;
        bv = valueB & mask;
        return true;
    }

    private static int SplitPrefix(string token, out string address, out bool hasPrefix)
    {
        var slash = token.IndexOf('/');
        if (slash < 0)
        {
            address = token;
            hasPrefix = false;
            return 128;
        }

        address = token.Substring(0, slash);
        if (int.TryParse(token.Substring(slash + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var bits) &&
            bits >= 0 && bits <= 128)
        {
            hasPrefix = true;
            return bits;
        }

        hasPrefix = false;
        return 128;
    }

    // A /0 must be handled separately: UInt128 shifts mask the count by 127, so `MaxValue << 128` would be MaxValue
    // rather than zero and a /0 would match nothing instead of everything.
    private static UInt128 MaskFor(int bits) =>
        bits == 0 ? UInt128.Zero : UInt128.MaxValue << (128 - bits);
}

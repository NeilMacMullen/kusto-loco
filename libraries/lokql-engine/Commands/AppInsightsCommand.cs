using AppInsightsSupport;
using CommandLine;
using KustoLoco.PluginSupport;

namespace Lokql.Engine.Commands;

/// <summary>
///     Issues a query against an application insights server
/// </summary>
public static class AppInsightsCommand
{
    // Application Insights durations are real-valued milliseconds, not KQL timespans.
    public const string SchemaCsv = """
                                    availabilityResults,timestamp,datetime
                                    availabilityResults,id,string
                                    availabilityResults,name,string
                                    availabilityResults,location,string
                                    availabilityResults,success,bool
                                    availabilityResults,message,string
                                    availabilityResults,size,real
                                    availabilityResults,duration,real
                                    availabilityResults,performanceBucket,string
                                    availabilityResults,itemType,string
                                    availabilityResults,customDimensions,dynamic
                                    availabilityResults,customMeasurements,dynamic
                                    availabilityResults,operation_Name,string
                                    availabilityResults,operation_Id,string
                                    availabilityResults,operation_ParentId,string
                                    availabilityResults,operation_SyntheticSource,string
                                    availabilityResults,session_Id,string
                                    availabilityResults,user_Id,string
                                    availabilityResults,user_AuthenticatedId,string
                                    availabilityResults,user_AccountId,string
                                    availabilityResults,application_Version,string
                                    availabilityResults,client_Type,string
                                    availabilityResults,client_Model,string
                                    availabilityResults,client_OS,string
                                    availabilityResults,client_IP,string
                                    availabilityResults,client_City,string
                                    availabilityResults,client_StateOrProvince,string
                                    availabilityResults,client_CountryOrRegion,string
                                    availabilityResults,client_Browser,string
                                    availabilityResults,cloud_RoleName,string
                                    availabilityResults,cloud_RoleInstance,string
                                    availabilityResults,appId,string
                                    availabilityResults,appName,string
                                    availabilityResults,iKey,string
                                    availabilityResults,sdkVersion,string
                                    availabilityResults,itemId,string
                                    availabilityResults,itemCount,int
                                    availabilityResults,_ResourceId,string
                                    browserTimings,timestamp,datetime
                                    browserTimings,name,string
                                    browserTimings,url,string
                                    browserTimings,networkDuration,real
                                    browserTimings,sendDuration,real
                                    browserTimings,receiveDuration,real
                                    browserTimings,processingDuration,real
                                    browserTimings,totalDuration,real
                                    browserTimings,performanceBucket,string
                                    browserTimings,customDimensions,dynamic
                                    browserTimings,customMeasurements,dynamic
                                    browserTimings,operation_Name,string
                                    browserTimings,operation_Id,string
                                    browserTimings,operation_ParentId,string
                                    browserTimings,operation_SyntheticSource,string
                                    browserTimings,session_Id,string
                                    browserTimings,user_Id,string
                                    browserTimings,user_AuthenticatedId,string
                                    browserTimings,user_AccountId,string
                                    browserTimings,application_Version,string
                                    browserTimings,client_Type,string
                                    browserTimings,client_Model,string
                                    browserTimings,client_OS,string
                                    browserTimings,client_IP,string
                                    browserTimings,client_City,string
                                    browserTimings,client_StateOrProvince,string
                                    browserTimings,client_CountryOrRegion,string
                                    browserTimings,client_Browser,string
                                    browserTimings,cloud_RoleName,string
                                    browserTimings,cloud_RoleInstance,string
                                    browserTimings,appId,string
                                    browserTimings,appName,string
                                    browserTimings,iKey,string
                                    browserTimings,sdkVersion,string
                                    browserTimings,itemId,string
                                    browserTimings,itemType,string
                                    browserTimings,itemCount,int
                                    browserTimings,_ResourceId,string
                                    customEvents,timestamp,datetime
                                    customEvents,name,string
                                    customEvents,itemType,string
                                    customEvents,customDimensions,dynamic
                                    customEvents,customMeasurements,dynamic
                                    customEvents,operation_Name,string
                                    customEvents,operation_Id,string
                                    customEvents,operation_ParentId,string
                                    customEvents,operation_SyntheticSource,string
                                    customEvents,session_Id,string
                                    customEvents,user_Id,string
                                    customEvents,user_AuthenticatedId,string
                                    customEvents,user_AccountId,string
                                    customEvents,application_Version,string
                                    customEvents,client_Type,string
                                    customEvents,client_Model,string
                                    customEvents,client_OS,string
                                    customEvents,client_IP,string
                                    customEvents,client_City,string
                                    customEvents,client_StateOrProvince,string
                                    customEvents,client_CountryOrRegion,string
                                    customEvents,client_Browser,string
                                    customEvents,cloud_RoleName,string
                                    customEvents,cloud_RoleInstance,string
                                    customEvents,appId,string
                                    customEvents,appName,string
                                    customEvents,iKey,string
                                    customEvents,sdkVersion,string
                                    customEvents,itemId,string
                                    customEvents,itemCount,int
                                    customEvents,_ResourceId,string
                                    customMetrics,timestamp,datetime
                                    customMetrics,name,string
                                    customMetrics,value,real
                                    customMetrics,valueCount,int
                                    customMetrics,valueSum,real
                                    customMetrics,valueMin,real
                                    customMetrics,valueMax,real
                                    customMetrics,valueStdDev,real
                                    customMetrics,customDimensions,dynamic
                                    customMetrics,operation_Name,string
                                    customMetrics,operation_Id,string
                                    customMetrics,operation_ParentId,string
                                    customMetrics,operation_SyntheticSource,string
                                    customMetrics,session_Id,string
                                    customMetrics,user_Id,string
                                    customMetrics,user_AuthenticatedId,string
                                    customMetrics,user_AccountId,string
                                    customMetrics,application_Version,string
                                    customMetrics,client_Type,string
                                    customMetrics,client_Model,string
                                    customMetrics,client_OS,string
                                    customMetrics,client_IP,string
                                    customMetrics,client_City,string
                                    customMetrics,client_StateOrProvince,string
                                    customMetrics,client_CountryOrRegion,string
                                    customMetrics,client_Browser,string
                                    customMetrics,cloud_RoleName,string
                                    customMetrics,cloud_RoleInstance,string
                                    customMetrics,appId,string
                                    customMetrics,appName,string
                                    customMetrics,iKey,string
                                    customMetrics,sdkVersion,string
                                    customMetrics,itemId,string
                                    customMetrics,itemType,string
                                    customMetrics,_ResourceId,string
                                    dependencies,timestamp,datetime
                                    dependencies,id,string
                                    dependencies,target,string
                                    dependencies,type,string
                                    dependencies,name,string
                                    dependencies,data,string
                                    dependencies,success,bool
                                    dependencies,resultCode,string
                                    dependencies,duration,real
                                    dependencies,performanceBucket,string
                                    dependencies,itemType,string
                                    dependencies,customDimensions,dynamic
                                    dependencies,customMeasurements,dynamic
                                    dependencies,operation_Name,string
                                    dependencies,operation_Id,string
                                    dependencies,operation_ParentId,string
                                    dependencies,operation_SyntheticSource,string
                                    dependencies,session_Id,string
                                    dependencies,user_Id,string
                                    dependencies,user_AuthenticatedId,string
                                    dependencies,user_AccountId,string
                                    dependencies,application_Version,string
                                    dependencies,client_Type,string
                                    dependencies,client_Model,string
                                    dependencies,client_OS,string
                                    dependencies,client_IP,string
                                    dependencies,client_City,string
                                    dependencies,client_StateOrProvince,string
                                    dependencies,client_CountryOrRegion,string
                                    dependencies,client_Browser,string
                                    dependencies,cloud_RoleName,string
                                    dependencies,cloud_RoleInstance,string
                                    dependencies,appId,string
                                    dependencies,appName,string
                                    dependencies,iKey,string
                                    dependencies,sdkVersion,string
                                    dependencies,itemId,string
                                    dependencies,itemCount,int
                                    dependencies,_ResourceId,string
                                    exceptions,timestamp,datetime
                                    exceptions,problemId,string
                                    exceptions,handledAt,string
                                    exceptions,type,string
                                    exceptions,message,string
                                    exceptions,assembly,string
                                    exceptions,method,string
                                    exceptions,outerType,string
                                    exceptions,outerMessage,string
                                    exceptions,outerAssembly,string
                                    exceptions,outerMethod,string
                                    exceptions,innermostType,string
                                    exceptions,innermostMessage,string
                                    exceptions,innermostAssembly,string
                                    exceptions,innermostMethod,string
                                    exceptions,severityLevel,int
                                    exceptions,details,dynamic
                                    exceptions,itemType,string
                                    exceptions,customDimensions,dynamic
                                    exceptions,customMeasurements,dynamic
                                    exceptions,operation_Name,string
                                    exceptions,operation_Id,string
                                    exceptions,operation_ParentId,string
                                    exceptions,operation_SyntheticSource,string
                                    exceptions,session_Id,string
                                    exceptions,user_Id,string
                                    exceptions,user_AuthenticatedId,string
                                    exceptions,user_AccountId,string
                                    exceptions,application_Version,string
                                    exceptions,client_Type,string
                                    exceptions,client_Model,string
                                    exceptions,client_OS,string
                                    exceptions,client_IP,string
                                    exceptions,client_City,string
                                    exceptions,client_StateOrProvince,string
                                    exceptions,client_CountryOrRegion,string
                                    exceptions,client_Browser,string
                                    exceptions,cloud_RoleName,string
                                    exceptions,cloud_RoleInstance,string
                                    exceptions,appId,string
                                    exceptions,appName,string
                                    exceptions,iKey,string
                                    exceptions,sdkVersion,string
                                    exceptions,itemId,string
                                    exceptions,itemCount,int
                                    exceptions,_ResourceId,string
                                    pageViews,timestamp,datetime
                                    pageViews,id,string
                                    pageViews,name,string
                                    pageViews,url,string
                                    pageViews,duration,real
                                    pageViews,performanceBucket,string
                                    pageViews,itemType,string
                                    pageViews,customDimensions,dynamic
                                    pageViews,customMeasurements,dynamic
                                    pageViews,operation_Name,string
                                    pageViews,operation_Id,string
                                    pageViews,operation_ParentId,string
                                    pageViews,operation_SyntheticSource,string
                                    pageViews,session_Id,string
                                    pageViews,user_Id,string
                                    pageViews,user_AuthenticatedId,string
                                    pageViews,user_AccountId,string
                                    pageViews,application_Version,string
                                    pageViews,client_Type,string
                                    pageViews,client_Model,string
                                    pageViews,client_OS,string
                                    pageViews,client_IP,string
                                    pageViews,client_City,string
                                    pageViews,client_StateOrProvince,string
                                    pageViews,client_CountryOrRegion,string
                                    pageViews,client_Browser,string
                                    pageViews,cloud_RoleName,string
                                    pageViews,cloud_RoleInstance,string
                                    pageViews,appId,string
                                    pageViews,appName,string
                                    pageViews,iKey,string
                                    pageViews,sdkVersion,string
                                    pageViews,itemId,string
                                    pageViews,itemCount,int
                                    pageViews,_ResourceId,string
                                    performanceCounters,timestamp,datetime
                                    performanceCounters,name,string
                                    performanceCounters,category,string
                                    performanceCounters,counter,string
                                    performanceCounters,instance,string
                                    performanceCounters,value,real
                                    performanceCounters,customDimensions,dynamic
                                    performanceCounters,operation_Name,string
                                    performanceCounters,operation_Id,string
                                    performanceCounters,operation_ParentId,string
                                    performanceCounters,operation_SyntheticSource,string
                                    performanceCounters,session_Id,string
                                    performanceCounters,user_Id,string
                                    performanceCounters,user_AuthenticatedId,string
                                    performanceCounters,user_AccountId,string
                                    performanceCounters,application_Version,string
                                    performanceCounters,client_Type,string
                                    performanceCounters,client_Model,string
                                    performanceCounters,client_OS,string
                                    performanceCounters,client_IP,string
                                    performanceCounters,client_City,string
                                    performanceCounters,client_StateOrProvince,string
                                    performanceCounters,client_CountryOrRegion,string
                                    performanceCounters,client_Browser,string
                                    performanceCounters,cloud_RoleName,string
                                    performanceCounters,cloud_RoleInstance,string
                                    performanceCounters,appId,string
                                    performanceCounters,appName,string
                                    performanceCounters,iKey,string
                                    performanceCounters,sdkVersion,string
                                    performanceCounters,itemId,string
                                    performanceCounters,itemType,string
                                    performanceCounters,_ResourceId,string
                                    traces,timestamp,datetime
                                    traces,message,string
                                    traces,severityLevel,int
                                    traces,itemType,string
                                    traces,customDimensions,dynamic
                                    traces,customMeasurements,dynamic
                                    traces,operation_Name,string
                                    traces,operation_Id,string
                                    traces,operation_ParentId,string
                                    traces,operation_SyntheticSource,string
                                    traces,session_Id,string
                                    traces,user_Id,string
                                    traces,user_AuthenticatedId,string
                                    traces,user_AccountId,string
                                    traces,application_Version,string
                                    traces,client_Type,string
                                    traces,client_Model,string
                                    traces,client_OS,string
                                    traces,client_IP,string
                                    traces,client_City,string
                                    traces,client_StateOrProvince,string
                                    traces,client_CountryOrRegion,string
                                    traces,client_Browser,string
                                    traces,cloud_RoleName,string
                                    traces,cloud_RoleInstance,string
                                    traces,appId,string
                                    traces,appName,string
                                    traces,iKey,string
                                    traces,sdkVersion,string
                                    traces,itemId,string
                                    traces,itemCount,int
                                    traces,_ResourceId,string
                                    requests,timestamp,datetime
                                    requests,id,string
                                    requests,source,string
                                    requests,name,string
                                    requests,url,string
                                    requests,success,bool
                                    requests,resultCode,string
                                    requests,duration,real
                                    requests,performanceBucket,string
                                    requests,itemType,string
                                    requests,customDimensions,dynamic
                                    requests,customMeasurements,dynamic
                                    requests,operation_Name,string
                                    requests,operation_Id,string
                                    requests,operation_ParentId,string
                                    requests,operation_SyntheticSource,string
                                    requests,session_Id,string
                                    requests,user_Id,string
                                    requests,user_AuthenticatedId,string
                                    requests,user_AccountId,string
                                    requests,application_Version,string
                                    requests,client_Type,string
                                    requests,client_Model,string
                                    requests,client_OS,string
                                    requests,client_IP,string
                                    requests,client_City,string
                                    requests,client_StateOrProvince,string
                                    requests,client_CountryOrRegion,string
                                    requests,client_Browser,string
                                    requests,cloud_RoleName,string
                                    requests,cloud_RoleInstance,string
                                    requests,appId,string
                                    requests,appName,string
                                    requests,iKey,string
                                    requests,sdkVersion,string
                                    requests,itemId,string
                                    requests,itemCount,int
                                    requests,_ResourceId,string
                                    """;

    internal static async Task RunAsync(ICommandContext context, Options o)
    {
        var console = context.Console;
        var blocks = context.InputProcessor;
        var settings = context.Settings;
        var ai = new ApplicationInsightsLogLoader(settings, console);

        var timespan = o.Timespan;
        if (!TimeRangeProcessor.ParseTime(timespan, out var t))
        {
            console.Warn($"Unable to parse timespan '{timespan}'");
            return;
        }

        if (blocks.IsComplete)
            return;

        var query = blocks.ConsumeNextBlock();
        var rid = o.Rid;
        var i = rid.IndexOf(':');
    

        console.Info("Running application insights query.  This may take a while....");
        var result = await ai.LoadTable(rid, query, t, DateTime.UtcNow);
        await context.InjectResult(result);
    }

    [Verb("appinsights", aliases: ["ai"],
        HelpText = """
                   Runs a query against application insights
                   The resourceId is the full resourceId of the application insights instance which can be obtained
                   from the JSON View of the Insights resource in the Azure portal.

                   The ResourceId can be prefixed with a tenantId and colon.  
                   This is optional but may be required if you have multiple tenants or if the application insights
                   instance is in a different tenant than the one you are currently logged into.

                   The timespan is a duration string which can be in the format of '7d', '30d', '1h' etc.
                   If not specified, the default is 24 hours.
                   
                   
                   Examples:
                   .set appservice /subscriptions/12a.... 
                   .appinsights $appservice 7d
                   traces | where message contains 'error'

                   .appinsights $appservice 30d
                   exceptions
                   | summarize count() by outerMessage
                   | render piechart

                   .set tenantid "ae...."
                   .set svc  "$tenantid:$appservice" 
                   .appinsights $svc 1d
                   traces | order by timestamp | take 100

                   """)]
    internal class Options
    {
        [Value(0, HelpText = "resourceId", Required = true)]
        public string Rid { get; set; } = string.Empty;

        [Value(1, HelpText = "timespan ")] public string Timespan { get; set; } = "1d";


    }

    public static void RegisterSchema(ICommandProcessor processor)
    {
       processor.RegisterSchema("appinsights",SchemaCsv);
    }
}

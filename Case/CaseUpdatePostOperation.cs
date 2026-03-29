using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;
using Underwriter.CRMPlugins.BusinessLogic;

namespace Underwriter.CRMPlugins.Case
{
    public class CaseUpdatePostOperation : IPlugin
    {
        private ITracingService _tracing;
        private IOrganizationService _service;
        public void Execute(IServiceProvider serviceProvider)
        {
            _tracing = (ITracingService)serviceProvider.GetService(typeof(ITracingService));
            var context = (IPluginExecutionContext)serviceProvider.GetService(typeof(IPluginExecutionContext));

            var serviceFactory = (IOrganizationServiceFactory)serviceProvider.GetService(typeof(IOrganizationServiceFactory));
            _service = serviceFactory.CreateOrganizationService(context.UserId);

            

            try
            {
                if (context.Depth > 1)
                    return;

                if (!context.InputParameters.Contains("Target") ||
                    !(context.InputParameters["Target"] is Entity target))
                    return;

                _tracing.Trace($"Entity: {target.LogicalName} | MessageName: {context.MessageName}");

                if (target.LogicalName != "incident")
                    return;

                Entity caseRecord = _service.Retrieve(target.LogicalName, target.Id, new ColumnSet("gg_queries_requests_type", "gg_businessstage"));
                if (caseRecord == null) return;

                if (!caseRecord.Contains("gg_businessstage"))
                {
                    _tracing.Trace("_businessstage not found");
                    return;
                }

               

                if (caseRecord.Contains("gg_queries_requests_type"))
                {
                    var QnRTypeRef = caseRecord.GetAttributeValue<EntityReference>("gg_queries_requests_type");

                    if(!(QnRTypeRef.Id == new Guid("e205c4d8-afeb-f011-8544-000d3a5b631c"))) //New Business Life
                        return;
                }

                else
                {
                    _tracing.Trace("qnr not found");
                    return;
                }

                    var caseService = new CaseService(_service, _tracing);

                caseService.ProcessRouting(caseRecord.Id);
            }
            catch (Exception ex)
            {
                _tracing.Trace("Routing Plugin Error: " + ex.ToString());
                throw;
            }

        }
    }
}



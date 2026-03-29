using System;
using System.Linq;
using Microsoft.Crm.Sdk.Messages;
using Microsoft.Xrm.Sdk;
using Microsoft.Xrm.Sdk.Query;

namespace Underwriter.CRMPlugins.BusinessLogic
{
    public class workflowStatusMap
    {
        public const int ProspectPolicy = 367540000;
        public const int NewBusiness = 367540001;
        public const int PendingSupervisorReviewForQualityCheck = 367540005;
        public const int PendingOperationManagerReview = 367540011;
        public const int DeclinedPEPSanctions = 367540012;
        public const int Validated = 367540013;
        public const int PendingMedicalUnderwritingReview = 367540014;
        public const int ConvertedToActivePolicy = 367540015;
        public const int PendingCOOApproval = 367540016;
        public const int CasePostponed = 367540017;
        public const int NoIrregularitiesFound = 367540018;
        public const int KYCFailedCorrectionsRequired = 367540019;
        public const int PendingMedicalUnderwritingReviewForQualityCheck = 367540020;
        public const int Declined = 367540021;
        public const int ValidatedByUnderwriter = 367540022;
        public const int ReinsuranceApprovalByUnderwriter = 367540023;
        public const int PendingOMReviewGT500K = 367540024;
    }
    public class TeamNamesMap
    {
        public const string Underwriting = "Underwriting Team";
        public const string Supervisor = "Supervisor";
        public const string SalesSupport = "Sales Support";
        public const string Isenia = "Isenia";
        public const string Manning = "Manning";
        public const string ChiefOperatingOfficer = "Chief Operating Officer";
        public const string StHill = "St. Hill";
        public const string Emanuel = "Emanuel";
        public const string Avidi = "Avidi "; 
        public const string CapitalInsuranceAgency = "Capital Insurance Agency";
        public const string CRDCustomerRelationDirect = "CRD (Customer Relation Direct)";
        public const string OperationManager = "Operation Manager";
        public const string CaseHandlerUW = "Case Handler (UW)";
    }
    public class CaseService
    {
        private readonly IOrganizationService _service;
        private readonly ITracingService _tracing;

        public CaseService(IOrganizationService service, ITracingService tracing)
        {
            _service = service;
            _tracing = tracing;
        }

        public void ProcessRouting(Guid caseId)
        {
            _tracing.Trace("Process Entered");
            var caseEntity = _service.Retrieve(
                "incident",
                caseId,
                new ColumnSet("gg_businessstage", "ownerid")
            );

            var workflowStatus = caseEntity
                .GetAttributeValue<OptionSetValue>("gg_businessstage")?.Value;

            if (workflowStatus == null)
                return;

            string teamToAssign = DetermineTeam(workflowStatus.Value);

            if (string.IsNullOrEmpty(teamToAssign))
                return;

            AssignIfDifferent(caseEntity, teamToAssign);
        }

        private string DetermineTeam(int workflowStatus)
        {
            switch (workflowStatus)
            {
                case workflowStatusMap.ReinsuranceApprovalByUnderwriter:
                case workflowStatusMap.PendingMedicalUnderwritingReview:
                case workflowStatusMap.PendingMedicalUnderwritingReviewForQualityCheck:
                    return TeamNamesMap.Underwriting;

                case workflowStatusMap.PendingSupervisorReviewForQualityCheck:
                    return TeamNamesMap.Supervisor;

                case workflowStatusMap.PendingOperationManagerReview:
                case workflowStatusMap.PendingOMReviewGT500K:
                    return TeamNamesMap.OperationManager;

                case workflowStatusMap.PendingCOOApproval:
                case workflowStatusMap.Validated:
                case workflowStatusMap.DeclinedPEPSanctions:
                    return TeamNamesMap.ChiefOperatingOfficer;

                case workflowStatusMap.NewBusiness:
                case workflowStatusMap.CasePostponed:
                case workflowStatusMap.Declined:
                case workflowStatusMap.ValidatedByUnderwriter:
                    return TeamNamesMap.CaseHandlerUW;

                default:
                    return null;
            }
        }

        private void AssignIfDifferent(Entity caseEntity, string teamName)
        {
            var currentOwner = caseEntity.GetAttributeValue<EntityReference>("ownerid");

            var team = GetTeamByName(teamName);
            if (team == null)
                return;

            if (currentOwner != null &&
                currentOwner.Id == team.Id &&
                currentOwner.LogicalName == "team")
            {
                _tracing.Trace("Already assigned correctly.");
                return;
            }

            var assignRequest = new AssignRequest
            {
                Assignee = new EntityReference("team", team.Id),
                Target = caseEntity.ToEntityReference()
            };

            _service.Execute(assignRequest);

            _tracing.Trace("Case assigned to team: " + teamName);
        }

        private Entity GetTeamByName(string teamName)
        {
            var query = new QueryExpression("team")
            {
                TopCount = 1,
                ColumnSet = new ColumnSet("teamid", "name")
            };
            var buLink = query.AddLink("businessunit", "businessunitid", "businessunitid", JoinOperator.LeftOuter);
            buLink.EntityAlias = "bu";
            buLink.Columns = new ColumnSet("businessunitid");

            
            query.Criteria.AddCondition("name", ConditionOperator.Equal, teamName);

            var orFilter = new FilterExpression(LogicalOperator.Or);
            orFilter.AddCondition("businessunitid", ConditionOperator.Equal, "19e9cbad-5cb9-f011-bbd3-000d3a5b631c");
            orFilter.AddCondition(new ConditionExpression("bu", "parentbusinessunitid", ConditionOperator.Equal, "1aea42e7-f70f-f111-8406-7ced8d6e4fd9"));

            query.Criteria.AddFilter(orFilter);

            return _service.RetrieveMultiple(query).Entities.FirstOrDefault();
        }
        
    }
}


FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
USER $APP_UID

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["BreviERP.sln", "global.json", "Directory.Build.props", "Directory.Packages.props", "./"]
COPY ["src/Bootstrapper/Host.Api/Host.Api.csproj", "src/Bootstrapper/Host.Api/"]

COPY ["src/BuildingBlocks/BuildingBlocks.Api/BuildingBlocks.Api.csproj", "src/BuildingBlocks/BuildingBlocks.Api/"]
COPY ["src/BuildingBlocks/BuildingBlocks.Observability/BuildingBlocks.Observability.csproj", "src/BuildingBlocks/BuildingBlocks.Observability/"]
COPY ["src/BuildingBlocks/BuildingBlocks.Application/BuildingBlocks.Application/BuildingBlocks.Application.csproj", "src/BuildingBlocks/BuildingBlocks.Application/BuildingBlocks.Application/"]
COPY ["src/BuildingBlocks/BuildingBlocks.Domain/BuildingBlocks.Domain/BuildingBlocks.Domain.csproj", "src/BuildingBlocks/BuildingBlocks.Domain/BuildingBlocks.Domain/"]
COPY ["src/BuildingBlocks/BuildingBlocks.Infrastructure/BuildingBlocks.Infrastructure/BuildingBlocks.Infrastructure.csproj", "src/BuildingBlocks/BuildingBlocks.Infrastructure/BuildingBlocks.Infrastructure/"]

COPY ["src/Modules/Catalog/Catalog.Api/Catalog.Api/Catalog.Api.csproj", "src/Modules/Catalog/Catalog.Api/Catalog.Api/"]
COPY ["src/Modules/Catalog/Catalog.Application/Catalog.Application/Catalog.Application.csproj", "src/Modules/Catalog/Catalog.Application/Catalog.Application/"]
COPY ["src/Modules/Catalog/Catalog.Domain/Catalog.Domain/Catalog.Domain.csproj", "src/Modules/Catalog/Catalog.Domain/Catalog.Domain/"]
COPY ["src/Modules/Catalog/Catalog.Infrastructure/Catalog.Infrastructure/Catalog.Infrastructure.csproj", "src/Modules/Catalog/Catalog.Infrastructure/Catalog.Infrastructure/"]
COPY ["src/Modules/Catalog/Catalog.Contracts/Catalog.Contracts/Catalog.Contracts.csproj", "src/Modules/Catalog/Catalog.Contracts/Catalog.Contracts/"]

COPY ["src/Modules/Accounting/Accounting.Api/Accounting.Api/Accounting.Api.csproj", "src/Modules/Accounting/Accounting.Api/Accounting.Api/"]
COPY ["src/Modules/Accounting/Accounting.Application/Accounting.Application/Accounting.Application.csproj", "src/Modules/Accounting/Accounting.Application/Accounting.Application/"]
COPY ["src/Modules/Accounting/Accounting.Domain/Accounting.Domain/Accounting.Domain.csproj", "src/Modules/Accounting/Accounting.Domain/Accounting.Domain/"]
COPY ["src/Modules/Accounting/Accounting.Infrastructure/Accounting.Infrastructure/Accounting.Infrastructure.csproj", "src/Modules/Accounting/Accounting.Infrastructure/Accounting.Infrastructure/"]
COPY ["src/Modules/Accounting/Accounting.Contracts/Accounting.Contracts/Accounting.Contracts.csproj", "src/Modules/Accounting/Accounting.Contracts/Accounting.Contracts/"]

COPY ["src/Modules/Counterparties/Counterparties.Api/Counterparties.Api/Counterparties.Api.csproj", "src/Modules/Counterparties/Counterparties.Api/Counterparties.Api/"]
COPY ["src/Modules/Counterparties/Counterparties.Application/Counterparties.Application/Counterparties.Application.csproj", "src/Modules/Counterparties/Counterparties.Application/Counterparties.Application/"]
COPY ["src/Modules/Counterparties/Counterparties.Domain/Counterparties.Domain/Counterparties.Domain.csproj", "src/Modules/Counterparties/Counterparties.Domain/Counterparties.Domain/"]
COPY ["src/Modules/Counterparties/Counterparties.Infrastructure/Counterparties.Infrastructure/Counterparties.Infrastructure.csproj", "src/Modules/Counterparties/Counterparties.Infrastructure/Counterparties.Infrastructure/"]
COPY ["src/Modules/Counterparties/Counterparties.Contracts/Counterparties.Contracts/Counterparties.Contracts.csproj", "src/Modules/Counterparties/Counterparties.Contracts/Counterparties.Contracts/"]
COPY ["src/Modules/Crm/Crm.Api/Crm.Api/Crm.Api.csproj", "src/Modules/Crm/Crm.Api/Crm.Api/"]
COPY ["src/Modules/Crm/Crm.Application/Crm.Application/Crm.Application.csproj", "src/Modules/Crm/Crm.Application/Crm.Application/"]
COPY ["src/Modules/Crm/Crm.Domain/Crm.Domain/Crm.Domain.csproj", "src/Modules/Crm/Crm.Domain/Crm.Domain/"]
COPY ["src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/Crm.Infrastructure.csproj", "src/Modules/Crm/Crm.Infrastructure/Crm.Infrastructure/"]
COPY ["src/Modules/Crm/Crm.Contracts/Crm.Contracts/Crm.Contracts.csproj", "src/Modules/Crm/Crm.Contracts/Crm.Contracts/"]

COPY ["src/Modules/Identity/Identity.Api/Identity.Api/Identity.Api.csproj", "src/Modules/Identity/Identity.Api/Identity.Api/"]
COPY ["src/Modules/Identity/Identity.Application/Identity.Application/Identity.Application.csproj", "src/Modules/Identity/Identity.Application/Identity.Application/"]
COPY ["src/Modules/Identity/Identity.Domain/Identity.Domain/Identity.Domain.csproj", "src/Modules/Identity/Identity.Domain/Identity.Domain/"]
COPY ["src/Modules/Identity/Identity.Infrastructure/Identity.Infrastructure/Identity.Infrastructure.csproj", "src/Modules/Identity/Identity.Infrastructure/Identity.Infrastructure/"]
COPY ["src/Modules/Identity/Identity.Contracts/Identity.Contracts/Identity.Contracts.csproj", "src/Modules/Identity/Identity.Contracts/Identity.Contracts/"]

COPY ["src/Modules/Reference/Reference.Api/Reference.Api/Reference.Api.csproj", "src/Modules/Reference/Reference.Api/Reference.Api/"]
COPY ["src/Modules/Reference/Reference.Application/Reference.Application/Reference.Application.csproj", "src/Modules/Reference/Reference.Application/Reference.Application/"]
COPY ["src/Modules/Reference/Reference.Domain/Reference.Domain/Reference.Domain.csproj", "src/Modules/Reference/Reference.Domain/Reference.Domain/"]
COPY ["src/Modules/Reference/Reference.Infrastructure/Reference.Infrastructure/Reference.Infrastructure.csproj", "src/Modules/Reference/Reference.Infrastructure/Reference.Infrastructure/"]
COPY ["src/Modules/Reference/Reference.Contracts/Reference.Contracts/Reference.Contracts.csproj", "src/Modules/Reference/Reference.Contracts/Reference.Contracts/"]

COPY ["src/Modules/Reminders/Reminders.Api/Reminders.Api/Reminders.Api.csproj", "src/Modules/Reminders/Reminders.Api/Reminders.Api/"]
COPY ["src/Modules/Reminders/Reminders.Application/Reminders.Application/Reminders.Application.csproj", "src/Modules/Reminders/Reminders.Application/Reminders.Application/"]
COPY ["src/Modules/Reminders/Reminders.Domain/Reminders.Domain/Reminders.Domain.csproj", "src/Modules/Reminders/Reminders.Domain/Reminders.Domain/"]
COPY ["src/Modules/Reminders/Reminders.Infrastructure/Reminders.Infrastructure/Reminders.Infrastructure.csproj", "src/Modules/Reminders/Reminders.Infrastructure/Reminders.Infrastructure/"]
COPY ["src/Modules/Reminders/Reminders.Contracts/Reminders.Contracts/Reminders.Contracts.csproj", "src/Modules/Reminders/Reminders.Contracts/Reminders.Contracts/"]
COPY ["src/Modules/Scheduling/Scheduling.Api/Scheduling.Api/Scheduling.Api.csproj", "src/Modules/Scheduling/Scheduling.Api/Scheduling.Api/"]
COPY ["src/Modules/Scheduling/Scheduling.Application/Scheduling.Application/Scheduling.Application.csproj", "src/Modules/Scheduling/Scheduling.Application/Scheduling.Application/"]
COPY ["src/Modules/Scheduling/Scheduling.Domain/Scheduling.Domain/Scheduling.Domain.csproj", "src/Modules/Scheduling/Scheduling.Domain/Scheduling.Domain/"]
COPY ["src/Modules/Scheduling/Scheduling.Infrastructure/Scheduling.Infrastructure/Scheduling.Infrastructure.csproj", "src/Modules/Scheduling/Scheduling.Infrastructure/Scheduling.Infrastructure/"]
COPY ["src/Modules/Scheduling/Scheduling.Contracts/Scheduling.Contracts/Scheduling.Contracts.csproj", "src/Modules/Scheduling/Scheduling.Contracts/Scheduling.Contracts/"]
COPY ["src/Modules/ActivityLog/ActivityLog.Api/ActivityLog.Api/ActivityLog.Api.csproj", "src/Modules/ActivityLog/ActivityLog.Api/ActivityLog.Api/"]
COPY ["src/Modules/ActivityLog/ActivityLog.Application/ActivityLog.Application/ActivityLog.Application.csproj", "src/Modules/ActivityLog/ActivityLog.Application/ActivityLog.Application/"]
COPY ["src/Modules/ActivityLog/ActivityLog.Domain/ActivityLog.Domain/ActivityLog.Domain.csproj", "src/Modules/ActivityLog/ActivityLog.Domain/ActivityLog.Domain/"]
COPY ["src/Modules/ActivityLog/ActivityLog.Infrastructure/ActivityLog.Infrastructure/ActivityLog.Infrastructure.csproj", "src/Modules/ActivityLog/ActivityLog.Infrastructure/ActivityLog.Infrastructure/"]
COPY ["src/Modules/ActivityLog/ActivityLog.Contracts/ActivityLog.Contracts/ActivityLog.Contracts.csproj", "src/Modules/ActivityLog/ActivityLog.Contracts/ActivityLog.Contracts/"]
COPY ["src/Modules/Deals/Deals.Api/Deals.Api/Deals.Api.csproj", "src/Modules/Deals/Deals.Api/Deals.Api/"]
COPY ["src/Modules/Deals/Deals.Application/Deals.Application/Deals.Application.csproj", "src/Modules/Deals/Deals.Application/Deals.Application/"]
COPY ["src/Modules/Deals/Deals.Domain/Deals.Domain/Deals.Domain.csproj", "src/Modules/Deals/Deals.Domain/Deals.Domain/"]
COPY ["src/Modules/Deals/Deals.Infrastructure/Deals.Infrastructure/Deals.Infrastructure.csproj", "src/Modules/Deals/Deals.Infrastructure/Deals.Infrastructure/"]
COPY ["src/Modules/Deals/Deals.Contracts/Deals.Contracts/Deals.Contracts.csproj", "src/Modules/Deals/Deals.Contracts/Deals.Contracts/"]
COPY ["src/Modules/Telephony/Telephony.Api/Telephony.Api/Telephony.Api.csproj", "src/Modules/Telephony/Telephony.Api/Telephony.Api/"]
COPY ["src/Modules/Telephony/Telephony.Application/Telephony.Application/Telephony.Application.csproj", "src/Modules/Telephony/Telephony.Application/Telephony.Application/"]
COPY ["src/Modules/Telephony/Telephony.Domain/Telephony.Domain/Telephony.Domain.csproj", "src/Modules/Telephony/Telephony.Domain/Telephony.Domain/"]
COPY ["src/Modules/Telephony/Telephony.Infrastructure/Telephony.Infrastructure/Telephony.Infrastructure.csproj", "src/Modules/Telephony/Telephony.Infrastructure/Telephony.Infrastructure/"]
COPY ["src/Modules/Telephony/Telephony.Contracts/Telephony.Contracts/Telephony.Contracts.csproj", "src/Modules/Telephony/Telephony.Contracts/Telephony.Contracts/"]
COPY ["src/Modules/Correspondence/Correspondence.Api/Correspondence.Api/Correspondence.Api.csproj", "src/Modules/Correspondence/Correspondence.Api/Correspondence.Api/"]
COPY ["src/Modules/Correspondence/Correspondence.Application/Correspondence.Application/Correspondence.Application.csproj", "src/Modules/Correspondence/Correspondence.Application/Correspondence.Application/"]
COPY ["src/Modules/Correspondence/Correspondence.Domain/Correspondence.Domain/Correspondence.Domain.csproj", "src/Modules/Correspondence/Correspondence.Domain/Correspondence.Domain/"]
COPY ["src/Modules/Correspondence/Correspondence.Infrastructure/Correspondence.Infrastructure/Correspondence.Infrastructure.csproj", "src/Modules/Correspondence/Correspondence.Infrastructure/Correspondence.Infrastructure/"]
COPY ["src/Modules/Correspondence/Correspondence.Contracts/Correspondence.Contracts/Correspondence.Contracts.csproj", "src/Modules/Correspondence/Correspondence.Contracts/Correspondence.Contracts/"]
COPY ["src/Modules/Shipping/Shipping.Api/Shipping.Api/Shipping.Api.csproj", "src/Modules/Shipping/Shipping.Api/Shipping.Api/"]
COPY ["src/Modules/Shipping/Shipping.Application/Shipping.Application/Shipping.Application.csproj", "src/Modules/Shipping/Shipping.Application/Shipping.Application/"]
COPY ["src/Modules/Shipping/Shipping.Domain/Shipping.Domain/Shipping.Domain.csproj", "src/Modules/Shipping/Shipping.Domain/Shipping.Domain/"]
COPY ["src/Modules/Shipping/Shipping.Infrastructure/Shipping.Infrastructure/Shipping.Infrastructure.csproj", "src/Modules/Shipping/Shipping.Infrastructure/Shipping.Infrastructure/"]
COPY ["src/Modules/Shipping/Shipping.Contracts/Shipping.Contracts/Shipping.Contracts.csproj", "src/Modules/Shipping/Shipping.Contracts/Shipping.Contracts/"]
COPY ["src/Modules/ManagerPayroll/ManagerPayroll.Api/ManagerPayroll.Api/ManagerPayroll.Api.csproj", "src/Modules/ManagerPayroll/ManagerPayroll.Api/ManagerPayroll.Api/"]
COPY ["src/Modules/ManagerPayroll/ManagerPayroll.Application/ManagerPayroll.Application/ManagerPayroll.Application.csproj", "src/Modules/ManagerPayroll/ManagerPayroll.Application/ManagerPayroll.Application/"]
COPY ["src/Modules/ManagerPayroll/ManagerPayroll.Domain/ManagerPayroll.Domain/ManagerPayroll.Domain.csproj", "src/Modules/ManagerPayroll/ManagerPayroll.Domain/ManagerPayroll.Domain/"]
COPY ["src/Modules/ManagerPayroll/ManagerPayroll.Infrastructure/ManagerPayroll.Infrastructure/ManagerPayroll.Infrastructure.csproj", "src/Modules/ManagerPayroll/ManagerPayroll.Infrastructure/ManagerPayroll.Infrastructure/"]
COPY ["src/Modules/ManagerPayroll/ManagerPayroll.Contracts/ManagerPayroll.Contracts/ManagerPayroll.Contracts.csproj", "src/Modules/ManagerPayroll/ManagerPayroll.Contracts/ManagerPayroll.Contracts/"]
COPY ["src/Modules/Media/Media.Api/Media.Api/Media.Api.csproj", "src/Modules/Media/Media.Api/Media.Api/"]
COPY ["src/Modules/Media/Media.Application/Media.Application/Media.Application.csproj", "src/Modules/Media/Media.Application/Media.Application/"]
COPY ["src/Modules/Media/Media.Domain/Media.Domain/Media.Domain.csproj", "src/Modules/Media/Media.Domain/Media.Domain/"]
COPY ["src/Modules/Media/Media.Infrastructure/Media.Infrastructure/Media.Infrastructure.csproj", "src/Modules/Media/Media.Infrastructure/Media.Infrastructure/"]
COPY ["src/Modules/Media/Media.Contracts/Media.Contracts/Media.Contracts.csproj", "src/Modules/Media/Media.Contracts/Media.Contracts/"]
COPY ["src/Modules/Production/Production.Api/Production.Api/Production.Api.csproj", "src/Modules/Production/Production.Api/Production.Api/"]
COPY ["src/Modules/Production/Production.Application/Production.Application/Production.Application.csproj", "src/Modules/Production/Production.Application/Production.Application/"]
COPY ["src/Modules/Production/Production.Domain/Production.Domain/Production.Domain.csproj", "src/Modules/Production/Production.Domain/Production.Domain/"]
COPY ["src/Modules/Production/Production.Infrastructure/Production.Infrastructure/Production.Infrastructure.csproj", "src/Modules/Production/Production.Infrastructure/Production.Infrastructure/"]
COPY ["src/Modules/Production/Production.Contracts/Production.Contracts/Production.Contracts.csproj", "src/Modules/Production/Production.Contracts/Production.Contracts/"]
COPY ["src/Modules/Purchasing/Purchasing.Api/Purchasing.Api/Purchasing.Api.csproj", "src/Modules/Purchasing/Purchasing.Api/Purchasing.Api/"]
COPY ["src/Modules/Purchasing/Purchasing.Application/Purchasing.Application/Purchasing.Application.csproj", "src/Modules/Purchasing/Purchasing.Application/Purchasing.Application/"]
COPY ["src/Modules/Purchasing/Purchasing.Domain/Purchasing.Domain/Purchasing.Domain.csproj", "src/Modules/Purchasing/Purchasing.Domain/Purchasing.Domain/"]
COPY ["src/Modules/Purchasing/Purchasing.Infrastructure/Purchasing.Infrastructure/Purchasing.Infrastructure.csproj", "src/Modules/Purchasing/Purchasing.Infrastructure/Purchasing.Infrastructure/"]
COPY ["src/Modules/Purchasing/Purchasing.Contracts/Purchasing.Contracts/Purchasing.Contracts.csproj", "src/Modules/Purchasing/Purchasing.Contracts/Purchasing.Contracts/"]
COPY ["src/Modules/Content/Content.Api/Content.Api/Content.Api.csproj", "src/Modules/Content/Content.Api/Content.Api/"]
COPY ["src/Modules/Content/Content.Application/Content.Application/Content.Application.csproj", "src/Modules/Content/Content.Application/Content.Application/"]
COPY ["src/Modules/Content/Content.Domain/Content.Domain/Content.Domain.csproj", "src/Modules/Content/Content.Domain/Content.Domain/"]
COPY ["src/Modules/Content/Content.Infrastructure/Content.Infrastructure/Content.Infrastructure.csproj", "src/Modules/Content/Content.Infrastructure/Content.Infrastructure/"]
COPY ["src/Modules/Content/Content.Contracts/Content.Contracts/Content.Contracts.csproj", "src/Modules/Content/Content.Contracts/Content.Contracts/"]
COPY ["src/Modules/Warehouse/Warehouse.Api/Warehouse.Api/Warehouse.Api.csproj", "src/Modules/Warehouse/Warehouse.Api/Warehouse.Api/"]
COPY ["src/Modules/Warehouse/Warehouse.Application/Warehouse.Application/Warehouse.Application.csproj", "src/Modules/Warehouse/Warehouse.Application/Warehouse.Application/"]
COPY ["src/Modules/Warehouse/Warehouse.Domain/Warehouse.Domain/Warehouse.Domain.csproj", "src/Modules/Warehouse/Warehouse.Domain/Warehouse.Domain/"]
COPY ["src/Modules/Warehouse/Warehouse.Infrastructure/Warehouse.Infrastructure/Warehouse.Infrastructure.csproj", "src/Modules/Warehouse/Warehouse.Infrastructure/Warehouse.Infrastructure/"]
COPY ["src/Modules/Warehouse/Warehouse.Contracts/Warehouse.Contracts/Warehouse.Contracts.csproj", "src/Modules/Warehouse/Warehouse.Contracts/Warehouse.Contracts/"]
COPY ["src/Modules/Ai/Ai.Api/Ai.Api/Ai.Api.csproj", "src/Modules/Ai/Ai.Api/Ai.Api/"]
COPY ["src/Modules/Ai/Ai.Application/Ai.Application/Ai.Application.csproj", "src/Modules/Ai/Ai.Application/Ai.Application/"]
COPY ["src/Modules/Ai/Ai.Domain/Ai.Domain/Ai.Domain.csproj", "src/Modules/Ai/Ai.Domain/Ai.Domain/"]
COPY ["src/Modules/Ai/Ai.Infrastructure/Ai.Infrastructure/Ai.Infrastructure.csproj", "src/Modules/Ai/Ai.Infrastructure/Ai.Infrastructure/"]
COPY ["src/Modules/Ai/Ai.Contracts/Ai.Contracts/Ai.Contracts.csproj", "src/Modules/Ai/Ai.Contracts/Ai.Contracts/"]

RUN dotnet restore "src/Bootstrapper/Host.Api/Host.Api.csproj"
COPY . .
RUN dotnet publish "src/Bootstrapper/Host.Api/Host.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-restore /p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "Host.Api.dll"]

/// <reference types="vite/client" />

declare module "procurementWeb/ProcurementApp" {
  import type { ComponentType } from "react";
  import type { PlatformRuntimeContext } from "./runtime/platformRuntime";

  export type ProcurementAppProps = {
    platformContext: PlatformRuntimeContext;
  };

  export const ProcurementApp: ComponentType<ProcurementAppProps>;
  const DefaultProcurementApp: ComponentType<ProcurementAppProps>;
  export default DefaultProcurementApp;
}

declare module "procurementWeb/widgets/PendingApprovals" {
  import type { ComponentType } from "react";
  import type { WidgetRuntimeContext } from "./runtime/platformRuntime";

  export type ProcurementWidgetProps = {
    widgetContext: WidgetRuntimeContext;
  };

  export const PendingApprovalsWidget: ComponentType<ProcurementWidgetProps>;
  const DefaultPendingApprovalsWidget: ComponentType<ProcurementWidgetProps>;
  export default DefaultPendingApprovalsWidget;
}

declare module "procurementWeb/widgets/MyPurchaseRequests" {
  import type { ComponentType } from "react";
  import type { WidgetRuntimeContext } from "./runtime/platformRuntime";

  export type ProcurementWidgetProps = {
    widgetContext: WidgetRuntimeContext;
  };

  export const MyPurchaseRequestsWidget: ComponentType<ProcurementWidgetProps>;
  const DefaultMyPurchaseRequestsWidget: ComponentType<ProcurementWidgetProps>;
  export default DefaultMyPurchaseRequestsWidget;
}

declare module "procurementWeb/widgets/RequestStatus" {
  import type { ComponentType } from "react";
  import type { WidgetRuntimeContext } from "./runtime/platformRuntime";

  export type ProcurementWidgetProps = {
    widgetContext: WidgetRuntimeContext;
  };

  export const RequestStatusWidget: ComponentType<ProcurementWidgetProps>;
  const DefaultRequestStatusWidget: ComponentType<ProcurementWidgetProps>;
  export default DefaultRequestStatusWidget;
}

declare module "procurementWeb/widgets/SpendTrend" {
  import type { ComponentType } from "react";
  import type { WidgetRuntimeContext } from "./runtime/platformRuntime";

  export type ProcurementWidgetProps = {
    widgetContext: WidgetRuntimeContext;
  };

  export const SpendTrendWidget: ComponentType<ProcurementWidgetProps>;
  const DefaultSpendTrendWidget: ComponentType<ProcurementWidgetProps>;
  export default DefaultSpendTrendWidget;
}

declare module "documentTrackingWeb/DocumentTrackingApp" {
  import type { ComponentType } from "react";
  import type { PlatformRuntimeContext } from "./runtime/platformRuntime";

  export type DocumentTrackingAppProps = {
    platformContext: PlatformRuntimeContext;
  };

  export const DocumentTrackingApp: ComponentType<DocumentTrackingAppProps>;
  const DefaultDocumentTrackingApp: ComponentType<DocumentTrackingAppProps>;
  export default DefaultDocumentTrackingApp;
}

declare module "documentTrackingWeb/widgets/DocumentStatusSummary" {
  import type { ComponentType } from "react";
  import type { WidgetRuntimeContext } from "./runtime/platformRuntime";

  export type DocumentWidgetProps = {
    widgetContext: WidgetRuntimeContext;
  };

  export const DocumentStatusSummaryWidget: ComponentType<DocumentWidgetProps>;
  const DefaultDocumentStatusSummaryWidget: ComponentType<DocumentWidgetProps>;
  export default DefaultDocumentStatusSummaryWidget;
}

declare module "documentTrackingWeb/widgets/DocumentAging" {
  import type { ComponentType } from "react";
  import type { WidgetRuntimeContext } from "./runtime/platformRuntime";

  export type DocumentWidgetProps = {
    widgetContext: WidgetRuntimeContext;
  };

  export const DocumentAgingWidget: ComponentType<DocumentWidgetProps>;
  const DefaultDocumentAgingWidget: ComponentType<DocumentWidgetProps>;
  export default DefaultDocumentAgingWidget;
}

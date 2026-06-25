export const dashboardNotifications = [
  {
    icon: "flag",
    tone: "orange",
    title: "Purchase order PO-10481 requires approval",
    meta: "Requested by Jason Lee - 10 minutes ago",
    unread: true
  },
  {
    icon: "doc",
    tone: "purple",
    title: "Invoice INV-7721 is pending receipt",
    meta: "Vendor: Acme Supplies - 1 hour ago",
    unread: true
  },
  {
    icon: "check",
    tone: "green",
    title: "Budget FY2024-Q2 is approved",
    meta: "Approved by Sarah Johnson - 3 hours ago",
    unread: false
  }
] as const;

export const dashboardActivity = [
  {
    initials: "JL",
    title: "Jason Lee created purchase order PO-10481",
    meta: "Procurement - 10 minutes ago"
  },
  {
    initials: "MG",
    title: "Maria Gomez approved invoice INV-7720",
    meta: "Finance - 45 minutes ago"
  },
  {
    initials: "YU",
    title: "You updated vendor Acme Supplies",
    meta: "Procurement - 2 hours ago"
  },
  {
    initials: "DK",
    title: "Daniel Kim submitted expense report EXP-9382",
    meta: "Finance - 3 hours ago"
  }
] as const;

export const dashboardTasks = [
  {
    title: "Approve purchase order PO-10481",
    meta: "Procurement - Due today",
    priority: "High",
    tone: "red"
  },
  {
    title: "Review contract renewal - Acme Supplies",
    meta: "Contracts - Due tomorrow",
    priority: "Medium",
    tone: "amber"
  },
  {
    title: "Reconcile Q2 travel expenses",
    meta: "Finance - Due Jun 15",
    priority: "Low",
    tone: "green"
  }
] as const;

export const procurementSummaryMetrics = [
  { label: "Open POs", value: "125", delta: "down 8 vs last month", tone: "blue" },
  { label: "PO Value", value: "$8.62M", delta: "up 14.5% vs last month", tone: "blue" },
  { label: "Receipts", value: "98", delta: "up 6 vs last month", tone: "blue" },
  { label: "Exceptions", value: "7", delta: "down 2 vs last month", tone: "green" }
] as const;

export const procurementSpendCategories = [
  { label: "Professional Services", width: "76%", amount: "$6.28M (25%)" },
  { label: "IT Equipment", width: "56%", amount: "$4.81M (20%)" },
  { label: "Facilities", width: "40%", amount: "$3.72M (15%)" }
] as const;

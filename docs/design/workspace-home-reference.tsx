
import React, { useState } from "react";

const workspaces = [
  { name: "My Workspace", type: "Owned", widgets: 5, updated: "Today", active: true },
  { name: "Procurement Review Board", type: "Shared", widgets: 4, updated: "Yesterday", active: false },
  { name: "Finance Operations", type: "Shared", widgets: 7, updated: "May 30", active: false },
  { name: "AP Review Queue", type: "Shared", widgets: 3, updated: "May 28", active: false },
];

const widgetLibrary = [
  { name: "Notifications", source: "Platform", icon: "bell" },
  { name: "Recent Activity", source: "Platform", icon: "wave" },
  { name: "Insights", source: "Platform", icon: "bulb" },
  { name: "Tasks", source: "Platform", icon: "task" },
  { name: "Procurement Summary", source: "Procurement", icon: "cart" },
  { name: "Pending Approvals", source: "Procurement", icon: "checkBox" },
];

const canvasWidgets = [
  { title: "Notifications", x: 1, y: 1, w: 2, h: 2, icon: "bell", selected: false },
  { title: "Insights", x: 3, y: 1, w: 2, h: 2, icon: "bulb", selected: true },
  { title: "Tasks", x: 1, y: 3, w: 2, h: 2, icon: "task", selected: false },
  { title: "Procurement Summary", x: 3, y: 3, w: 3, h: 2, icon: "cart", selected: false },
];

function Icon({ name, size = 18 }) {
  const common = { width: size, height: size, viewBox: "0 0 24 24", fill: "none", stroke: "currentColor", strokeWidth: 2, strokeLinecap: "round", strokeLinejoin: "round" };
  const icons = {
    bell: <><path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9" /><path d="M10 21h4" /></>,
    wave: <path d="M3 12h4l2-6 4 12 2-6h6" />,
    bulb: <><path d="M9 18h6" /><path d="M10 22h4" /><path d="M8.5 14a6 6 0 1 1 7 0c-.8.7-1.5 1.5-1.5 3h-4c0-1.5-.7-2.3-1.5-3z" /></>,
    task: <><rect x="4" y="5" width="16" height="16" rx="2" /><path d="m8 12 2 2 5-5" /><path d="M8 17h8" /></>,
    cart: <><path d="M6 6h15l-2 8H8L6 3H3" /><circle cx="9" cy="20" r="1" /><circle cx="18" cy="20" r="1" /></>,
    checkBox: <><path d="M5 5h14v14H5z" /><path d="m8 12 2.5 2.5L16 9" /></>,
    plus: <><path d="M12 5v14" /><path d="M5 12h14" /></>,
    search: <><circle cx="11" cy="11" r="7" /><path d="M20 20l-3.5-3.5" /></>,
    more: <><circle cx="5" cy="12" r="1" /><circle cx="12" cy="12" r="1" /><circle cx="19" cy="12" r="1" /></>,
    edit: <><path d="M12 20h9" /><path d="M16.5 3.5a2.1 2.1 0 0 1 3 3L7 19l-4 1 1-4Z" /></>,
    save: <><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2Z" /><path d="M17 21v-8H7v8" /><path d="M7 3v5h8" /></>,
    eye: <><path d="M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12Z" /><circle cx="12" cy="12" r="3" /></>,
    share: <><circle cx="18" cy="5" r="3" /><circle cx="6" cy="12" r="3" /><circle cx="18" cy="19" r="3" /><path d="m8.6 10.7 6.8-4.4" /><path d="m8.6 13.3 6.8 4.4" /></>,
    gear: <><circle cx="12" cy="12" r="3" /><path d="M19.4 15a1.7 1.7 0 0 0 .3 1.9l.1.1a2 2 0 1 1-2.8 2.8l-.1-.1a1.7 1.7 0 0 0-1.9-.3 1.7 1.7 0 0 0-1 1.6V21a2 2 0 1 1-4 0v-.1a1.7 1.7 0 0 0-1-1.6 1.7 1.7 0 0 0-1.9.3l-.1.1a2 2 0 1 1-2.8-2.8l.1-.1A1.7 1.7 0 0 0 4.6 15a1.7 1.7 0 0 0-1.6-1H3a2 2 0 1 1 0-4h.1a1.7 1.7 0 0 0 1.6-1 1.7 1.7 0 0 0-.3-1.9l-.1-.1a2 2 0 1 1 2.8-2.8l.1.1A1.7 1.7 0 0 0 9 4.6a1.7 1.7 0 0 0 1-1.6V3a2 2 0 1 1 4 0v.1a1.7 1.7 0 0 0 1 1.6 1.7 1.7 0 0 0 1.9-.3l.1-.1a2 2 0 1 1 2.8 2.8l-.1.1a1.7 1.7 0 0 0-.3 1.9 1.7 1.7 0 0 0 1.6 1h.1a2 2 0 1 1 0 4h-.1a1.7 1.7 0 0 0-1.6 1Z" /></>,
    home: <><path d="M3 11 12 3l9 8" /><path d="M5 10v11h14V10" /></>,
    grid: <><rect x="3" y="3" width="7" height="7" rx="1" /><rect x="14" y="3" width="7" height="7" rx="1" /><rect x="3" y="14" width="7" height="7" rx="1" /><rect x="14" y="14" width="7" height="7" rx="1" /></>,
  };
  return <svg {...common}>{icons[name] || icons.grid}</svg>;
}

function TopBar() {
  return (
    <header className="topbar">
      <div className="brand"><span className="brand-mark" /><span className="brand-name">Nexora</span></div>
      <nav className="nav"><button>Home</button><button>Apps</button><button className="active">Workspaces</button><button>Marketplace</button><button>Admin</button></nav>
      <div className="top-actions"><button className="business-unit">Global Operations</button><button className="bell-dot"><Icon name="bell" size={19} /><span>2</span></button><button className="avatar">OM</button></div>
    </header>
  );
}

function WorkspaceNavigator() {
  return (
    <aside className="left-panel">
      <div className="panel-section-head"><h2>Workspaces</h2><button><Icon name="plus" size={16} /></button></div>
      <div className="search-box"><Icon name="search" size={16} /><span>Search workspaces</span></div>
      <div className="nav-group-title">My Workspaces</div>
      <div className="workspace-list">
        {workspaces.slice(0, 1).map((workspace) => <WorkspaceItem key={workspace.name} workspace={workspace} />)}
      </div>
      <div className="nav-group-title">Shared With Me</div>
      <div className="workspace-list">
        {workspaces.slice(1).map((workspace) => <WorkspaceItem key={workspace.name} workspace={workspace} />)}
      </div>
    </aside>
  );
}

function WorkspaceItem({ workspace }) {
  return (
    <button className={workspace.active ? "workspace-item active" : "workspace-item"}>
      <strong>{workspace.name}</strong>
      <span>{workspace.type} • {workspace.widgets} widgets</span>
      <em>Updated {workspace.updated}</em>
    </button>
  );
}

function CanvasWidget({ widget }) {
  const style = { gridColumn: `${widget.x} / span ${widget.w}`, gridRow: `${widget.y} / span ${widget.h}` };
  return (
    <div className={widget.selected ? "canvas-widget selected" : "canvas-widget"} style={style}>
      <div className="canvas-widget-head"><span><Icon name={widget.icon} size={17} />{widget.title}</span><Icon name="more" size={16} /></div>
      <div className="widget-placeholder"><div /><div /><div /></div>
      <span className="resize-handle" />
    </div>
  );
}

function WorkspaceCanvas() {
  return (
    <section className="center-panel">
      <div className="workspace-editor-head">
        <div>
          <div className="eyebrow">Workspace Builder</div>
          <h1>My Workspace</h1>
          <p>Owned • Edit access • 5 widgets • Last saved 2 minutes ago</p>
        </div>
        <div className="editor-actions"><button className="btn"><Icon name="eye" size={16} />Preview</button><button className="btn"><Icon name="edit" size={16} />Edit Layout</button><button className="btn primary"><Icon name="save" size={16} />Save Changes</button><button className="btn icon"><Icon name="more" size={18} /></button></div>
      </div>
      <div className="canvas-shell">
        <div className="canvas-toolbar"><span>12-column canvas</span><span>Drag • Resize • Configure</span></div>
        <div className="canvas-grid">
          {canvasWidgets.map((widget) => <CanvasWidget key={widget.title} widget={widget} />)}
          <div className="drop-zone">Drop widgets here</div>
        </div>
      </div>
    </section>
  );
}

function RightPanel() {
  const [tab, setTab] = useState("Widgets");
  return (
    <aside className="right-panel">
      <div className="tabs"><button className={tab === "Widgets" ? "active" : ""} onClick={() => setTab("Widgets")}>Widgets</button><button className={tab === "Properties" ? "active" : ""} onClick={() => setTab("Properties")}>Properties</button></div>
      {tab === "Widgets" ? <WidgetLibrary /> : <PropertiesPanel />}
    </aside>
  );
}

function WidgetLibrary() {
  return (
    <div className="right-content">
      <div className="search-box compact"><Icon name="search" size={16} /><span>Search widgets</span></div>
      <div className="library-list">
        {widgetLibrary.map((widget) => <div className="library-item" key={widget.name}><span className="library-icon"><Icon name={widget.icon} size={17} /></span><div><strong>{widget.name}</strong><em>{widget.source}</em></div><button>Add</button></div>)}
      </div>
    </div>
  );
}

function PropertiesPanel() {
  return (
    <div className="right-content">
      <div className="selected-card"><div className="selected-icon"><Icon name="bulb" size={22} /></div><strong>Insights</strong><span>Platform widget</span></div>
      <label>Widget title<input value="Insights" readOnly /></label>
      <label>Refresh interval<select value="5m" readOnly><option>5m</option></select></label>
      <label>Default size<select value="Large" readOnly><option>Large</option></select></label>
      <button className="btn danger">Remove Widget</button>
    </div>
  );
}

function WorkspaceBuilderMockup() {
  return (
    <div className="page-shell">
      <BuilderStyles />
      <TopBar />
      <main className="builder-layout">
        <WorkspaceNavigator />
        <WorkspaceCanvas />
        <RightPanel />
      </main>
    </div>
  );
}

function BuilderStyles() {
  return <style>{`
    *{box-sizing:border-box}.page-shell{min-height:100vh;background:#f8fafc;color:#0f172a;font-family:Inter,ui-sans-serif,system-ui,-apple-system,BlinkMacSystemFont,"Segoe UI",sans-serif}.topbar{height:70px;background:rgba(255,255,255,.96);border-bottom:1px solid #e5e7eb;display:flex;align-items:center;padding:0 34px;gap:28px;position:sticky;top:0;z-index:20}.brand{display:flex;align-items:center;gap:12px;min-width:155px}.brand-mark{width:38px;height:28px;position:relative}.brand-mark:before,.brand-mark:after{content:"";position:absolute;top:0;width:12px;height:28px;border-radius:7px;background:linear-gradient(180deg,#2563eb,#60a5fa);transform:skewX(-14deg)}.brand-mark:before{left:4px}.brand-mark:after{left:20px}.brand-name{font-size:26px;line-height:1;font-weight:800;letter-spacing:-.04em}.nav{height:100%;display:flex;align-items:center;gap:30px;margin-left:18px}.nav button{height:100%;border:0;background:transparent;font-size:14px;font-weight:800;color:#1f2937;cursor:pointer;position:relative}.nav button.active{color:#0757d9}.nav button.active:after{content:"";height:3px;background:#1d4ed8;position:absolute;left:0;right:0;bottom:0;border-radius:999px}.top-actions{margin-left:auto;display:flex;align-items:center;gap:14px}.business-unit{height:36px;border:1px solid #e5e7eb;background:#fff;border-radius:9px;padding:0 16px;font-size:13px;font-weight:800;color:#334155}.bell-dot{width:36px;height:36px;border:0;background:#fff;border-radius:10px;position:relative;color:#334155}.bell-dot span{position:absolute;right:0;top:0;background:#1d4ed8;color:#fff;border-radius:999px;font-size:10px;font-weight:900;min-width:16px;height:16px;line-height:16px}.avatar{width:38px;height:38px;border:0;border-radius:999px;background:linear-gradient(135deg,#7c2d12,#f7c59f);color:#fff;font-size:11px;font-weight:900}.builder-layout{height:calc(100vh - 70px);display:grid;grid-template-columns:290px minmax(640px,1fr) 340px;gap:18px;padding:18px}.left-panel,.right-panel,.center-panel{background:#fff;border:1px solid #e5e7eb;border-radius:16px;box-shadow:0 12px 28px rgba(15,23,42,.05);min-height:0}.left-panel{padding:18px}.panel-section-head{display:flex;align-items:center;justify-content:space-between;margin-bottom:16px}.panel-section-head h2{margin:0;font-size:18px;font-weight:900}.panel-section-head button{width:32px;height:32px;border:0;background:#0757d9;color:#fff;border-radius:10px}.search-box{height:40px;border:1px solid #e5e7eb;border-radius:12px;background:#f8fafc;color:#94a3b8;display:flex;align-items:center;gap:10px;padding:0 12px;font-size:13px;font-weight:700;margin-bottom:18px}.search-box.compact{margin-bottom:14px}.nav-group-title{margin:18px 0 8px;color:#64748b;font-size:11px;font-weight:900;text-transform:uppercase;letter-spacing:.08em}.workspace-list{display:flex;flex-direction:column;gap:10px}.workspace-item{width:100%;border:1px solid #e5e7eb;border-radius:14px;background:#fff;padding:14px;text-align:left;color:#0f172a}.workspace-item.active{border-color:#bfdbfe;background:#eff6ff;box-shadow:inset 3px 0 0 #2563eb}.workspace-item strong{display:block;font-size:14px;font-weight:900}.workspace-item span,.workspace-item em{display:block;margin-top:5px;font-size:12px;color:#64748b;font-style:normal;font-weight:700}.center-panel{display:flex;flex-direction:column;overflow:hidden}.workspace-editor-head{padding:22px 24px;border-bottom:1px solid #e5e7eb;display:flex;align-items:center;justify-content:space-between;gap:20px}.eyebrow{font-size:11px;font-weight:900;color:#2563eb;text-transform:uppercase;letter-spacing:.08em}.workspace-editor-head h1{margin:6px 0 0;font-size:28px;font-weight:900;letter-spacing:-.04em}.workspace-editor-head p{margin:6px 0 0;font-size:13px;font-weight:700;color:#64748b}.editor-actions{display:flex;align-items:center;gap:10px;flex-wrap:wrap}.btn{height:36px;border:1px solid #e5e7eb;background:#fff;color:#334155;border-radius:10px;padding:0 14px;font-size:13px;font-weight:900;display:inline-flex;align-items:center;gap:8px}.btn.primary{background:#0757d9;color:#fff;border-color:#0757d9}.btn.icon{width:36px;padding:0;justify-content:center}.btn.danger{width:100%;justify-content:center;color:#dc2626;background:#fff1f2;border-color:#fecdd3}.canvas-shell{flex:1;padding:18px;background:#f8fafc;min-height:0}.canvas-toolbar{height:38px;display:flex;justify-content:space-between;align-items:center;color:#64748b;font-size:12px;font-weight:800;padding:0 4px}.canvas-grid{height:calc(100% - 38px);border:1px solid #dbe3ee;border-radius:16px;background-color:#f9fbff;background-image:radial-gradient(#cbd5e1 1px,transparent 1px);background-size:18px 18px;display:grid;grid-template-columns:repeat(6,1fr);grid-template-rows:repeat(5,120px);gap:14px;padding:16px;overflow:auto}.canvas-widget{background:#fff;border:1px solid #e5e7eb;border-radius:14px;box-shadow:0 12px 24px rgba(15,23,42,.07);position:relative;padding:14px}.canvas-widget.selected{border:2px solid #2563eb;box-shadow:0 0 0 4px rgba(37,99,235,.12)}.canvas-widget-head{display:flex;align-items:center;justify-content:space-between;font-size:13px;font-weight:900;color:#0f172a}.canvas-widget-head span{display:flex;align-items:center;gap:8px}.widget-placeholder{margin-top:18px;display:flex;flex-direction:column;gap:10px}.widget-placeholder div{height:10px;background:#e5e7eb;border-radius:999px}.widget-placeholder div:nth-child(2){width:70%}.widget-placeholder div:nth-child(3){width:44%}.resize-handle{position:absolute;right:8px;bottom:8px;width:12px;height:12px;border-right:2px solid #94a3b8;border-bottom:2px solid #94a3b8}.drop-zone{border:2px dashed #cbd5e1;border-radius:14px;color:#94a3b8;font-weight:900;display:flex;align-items:center;justify-content:center;grid-column:6/span 1;grid-row:1/span 5}.right-panel{overflow:hidden}.tabs{height:54px;border-bottom:1px solid #e5e7eb;display:grid;grid-template-columns:1fr 1fr}.tabs button{border:0;background:#fff;font-weight:900;color:#64748b}.tabs button.active{color:#0757d9;box-shadow:inset 0 -3px 0 #0757d9}.right-content{padding:18px}.library-list{display:flex;flex-direction:column;gap:12px}.library-item{border:1px solid #e5e7eb;border-radius:14px;padding:12px;display:grid;grid-template-columns:38px 1fr auto;gap:12px;align-items:center}.library-icon{width:38px;height:38px;border-radius:12px;background:#eff6ff;color:#2563eb;display:grid;place-items:center}.library-item strong{display:block;font-size:13px;font-weight:900}.library-item em{display:block;margin-top:4px;font-size:12px;color:#64748b;font-style:normal;font-weight:700}.library-item button{height:30px;border:0;background:#0757d9;color:#fff;border-radius:9px;padding:0 12px;font-size:12px;font-weight:900}.selected-card{border:1px solid #e5e7eb;border-radius:16px;padding:18px;text-align:center;margin-bottom:18px;background:#f8fafc}.selected-icon{width:54px;height:54px;border-radius:18px;background:#eff6ff;color:#2563eb;display:grid;place-items:center;margin:0 auto 10px}.selected-card strong{display:block;font-weight:900}.selected-card span{display:block;margin-top:5px;color:#64748b;font-size:12px;font-weight:700}.right-content label{display:block;margin-bottom:14px;font-size:12px;font-weight:900;color:#475569}.right-content input,.right-content select{margin-top:7px;width:100%;height:38px;border:1px solid #e5e7eb;border-radius:10px;padding:0 12px;background:#fff;font-weight:700;color:#0f172a}@media(max-width:1240px){.builder-layout{grid-template-columns:1fr}.left-panel,.right-panel{min-height:auto}.canvas-grid{grid-template-columns:repeat(2,1fr);grid-template-rows:auto}.canvas-widget,.drop-zone{grid-column:auto!important;grid-row:auto!important;min-height:150px}.nav{display:none}}
  `}</style>;
}

export default WorkspaceBuilderMockup;

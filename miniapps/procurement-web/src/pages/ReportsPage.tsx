export function ReportsPage() {
  return (
    <section className="procurement-page">
      <div className="procurement-page-heading">
        <span className="procurement-section-kicker">Procurement analytics</span>
        <h2>Reports</h2>
        <p>Spend snapshots, cycle time, and approval bottlenecks will be reported here.</p>
      </div>

      <div className="procurement-placeholder-grid">
        <article className="procurement-panel procurement-report-panel">
          <h2>Open request value</h2>
          <strong>PHP 0</strong>
          <p>Updates as requests are created and submitted.</p>
        </article>
        <article className="procurement-panel procurement-report-panel">
          <h2>Approval cycle time</h2>
          <strong>--</strong>
          <p>Requires completed approval events.</p>
        </article>
      </div>
    </section>
  );
}

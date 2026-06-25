export function VendorsPage() {
  return (
    <section className="procurement-page">
      <div className="procurement-page-heading">
        <span className="procurement-section-kicker">Supplier operations</span>
        <h2>Vendors</h2>
        <p>Vendor records, qualification reviews, and sourcing history will live here.</p>
      </div>

      <div className="procurement-placeholder-grid">
        <article className="procurement-panel">
          <h2>Active vendors</h2>
          <p>Approved vendor profiles and preferred supplier tags are coming in a later workflow.</p>
        </article>
        <article className="procurement-panel">
          <h2>Pending review</h2>
          <p>Compliance checks and renewal reminders will appear once vendor onboarding is enabled.</p>
        </article>
      </div>
    </section>
  );
}

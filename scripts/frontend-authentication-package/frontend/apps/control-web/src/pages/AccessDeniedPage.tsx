import { Link } from "react-router-dom";

export function AccessDeniedPage(): React.JSX.Element {
  return (
    <main className="centered-page">
      <section className="card">
        <h1>Access denied</h1>
        <p>Your account does not have permission to open this page.</p>
        <Link to="/">Return to dashboard</Link>
      </section>
    </main>
  );
}

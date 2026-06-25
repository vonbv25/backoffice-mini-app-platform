import { Component, type ErrorInfo, type ReactNode } from "react";

type RemoteModuleBoundaryProps = {
  children: ReactNode;
  moduleName: string;
};

type RemoteModuleBoundaryState = {
  error?: Error;
};

export class RemoteModuleBoundary extends Component<
  RemoteModuleBoundaryProps,
  RemoteModuleBoundaryState
> {
  override state: RemoteModuleBoundaryState = {};

  static getDerivedStateFromError(error: Error): RemoteModuleBoundaryState {
    return { error };
  }

  override componentDidCatch(error: Error, errorInfo: ErrorInfo) {
    console.error(`Failed to render remote module: ${this.props.moduleName}`, error, errorInfo);
  }

  override render() {
    if (this.state.error) {
      return (
        <section className="remote-module-state" role="alert">
          <h1>{this.props.moduleName} unavailable</h1>
          <p>The remote module could not be loaded. Confirm the mini-app dev server is running.</p>
        </section>
      );
    }

    return this.props.children;
  }
}

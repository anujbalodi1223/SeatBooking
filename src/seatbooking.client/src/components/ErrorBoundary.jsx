import { Component } from 'react'

// there is no hook for this yet, error boundaries still have to be class components
export default class ErrorBoundary extends Component {
  state = { hasError: false }

  static getDerivedStateFromError() {
    return { hasError: true }
  }

  componentDidCatch(error, info) {
    console.error('UI crashed', error, info.componentStack)
  }

  render() {
    if (this.state.hasError) {
      return (
        <div className="empty-state">
          <div className="empty-icon">😵</div>
          <h3>Something went wrong on this page</h3>
          <p>Try reloading. If it keeps happening, go back to the events list.</p>
          <div className="actions">
            <button type="button" className="btn btn-outline" onClick={() => window.location.reload()}>
              Reload
            </button>
            <a href="/" className="btn">
              Back to events
            </a>
          </div>
        </div>
      )
    }

    return this.props.children
  }
}

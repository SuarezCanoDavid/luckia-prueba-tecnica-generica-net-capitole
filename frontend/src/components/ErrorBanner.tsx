import type { ReactNode } from 'react';

export type ErrorBannerProps = {
  message: ReactNode;
  onRetry?: () => void;
};

export const ErrorBanner = ({ message, onRetry }: ErrorBannerProps) => {
  return (
    <div className="error-banner" role="alert">
      <span>{message}</span>
      {onRetry && (
        <button type="button" className="btn btn--secondary" onClick={onRetry}>
          Reintentar
        </button>
      )}
    </div>
  );
};

import type { InputHTMLAttributes } from 'react';

export type FormFieldProps = InputHTMLAttributes<HTMLInputElement> & {
  label: string;
  error?: string;
  errorId: string;
};

export const FormField = ({ label, error, errorId, ...inputProps }: FormFieldProps) => {
  return (
    <label className="field">
      <span>{label}</span>
      <input
        {...inputProps}
        aria-invalid={error ? 'true' : 'false'}
        aria-describedby={error ? errorId : undefined}
      />
      {error && (
        <span id={errorId} className="field-error" role="alert">
          {error}
        </span>
      )}
    </label>
  );
};

import type { InputHTMLAttributes, ReactNode, SelectHTMLAttributes, TextareaHTMLAttributes } from 'react';

interface BaseFieldProps {
  label?: string;
  helperText?: string;
  error?: string;
  id?: string;
}

export interface InputFieldProps extends BaseFieldProps, InputHTMLAttributes<HTMLInputElement> {}

export function InputField({
  label,
  helperText,
  error,
  id,
  className = '',
  ...rest
}: InputFieldProps) {
  const inputId = id ?? (label ? `field-${label.toLowerCase().replace(/[^a-z0-9]+/g, '-')}` : undefined);
  return (
    <div className="field">
      {label && (
        <label className="field-label" htmlFor={inputId}>
          {label}
        </label>
      )}
      <input
        id={inputId}
        className={`field-input ${error ? 'field-input-error' : ''} ${className}`.trim()}
        aria-invalid={Boolean(error)}
        {...rest}
      />
      {error ? (
        <span className="field-error">{error}</span>
      ) : helperText ? (
        <span className="field-helper">{helperText}</span>
      ) : null}
    </div>
  );
}

export interface SelectFieldProps extends BaseFieldProps, SelectHTMLAttributes<HTMLSelectElement> {
  children: ReactNode;
}

export function SelectField({
  label,
  helperText,
  error,
  id,
  className = '',
  children,
  ...rest
}: SelectFieldProps) {
  const selectId = id ?? (label ? `select-${label.toLowerCase().replace(/[^a-z0-9]+/g, '-')}` : undefined);
  return (
    <div className="field">
      {label && (
        <label className="field-label" htmlFor={selectId}>
          {label}
        </label>
      )}
      <select
        id={selectId}
        className={`field-select ${error ? 'field-input-error' : ''} ${className}`.trim()}
        aria-invalid={Boolean(error)}
        {...rest}
      >
        {children}
      </select>
      {error ? (
        <span className="field-error">{error}</span>
      ) : helperText ? (
        <span className="field-helper">{helperText}</span>
      ) : null}
    </div>
  );
}

export interface TextAreaFieldProps extends BaseFieldProps, TextareaHTMLAttributes<HTMLTextAreaElement> {}

export function TextAreaField({
  label,
  helperText,
  error,
  id,
  className = '',
  ...rest
}: TextAreaFieldProps) {
  const areaId = id ?? (label ? `area-${label.toLowerCase().replace(/[^a-z0-9]+/g, '-')}` : undefined);
  return (
    <div className="field">
      {label && (
        <label className="field-label" htmlFor={areaId}>
          {label}
        </label>
      )}
      <textarea
        id={areaId}
        className={`field-textarea ${error ? 'field-input-error' : ''} ${className}`.trim()}
        aria-invalid={Boolean(error)}
        {...rest}
      />
      {error ? (
        <span className="field-error">{error}</span>
      ) : helperText ? (
        <span className="field-helper">{helperText}</span>
      ) : null}
    </div>
  );
}

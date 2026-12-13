import React, { useEffect } from 'react';
import { AlertTriangle, CheckCircle, Info, X } from 'lucide-react';

export interface PropiedadesToast {
  mensaje: string;
  tipo?: 'error' | 'success' | 'info';
  alCerrar: () => void;
}

export const NotificacionToast: React.FC<PropiedadesToast> = ({ mensaje, tipo = 'error', alCerrar }) => {
  useEffect(() => {
    const temporizador = setTimeout(() => {
      alCerrar();
    }, 6000);
    return () => clearTimeout(temporizador);
  }, [alCerrar]);

  const obtenerIcono = () => {
    switch (tipo) {
      case 'success':
        return <CheckCircle size={20} color="var(--success-color)" />;
      case 'info':
        return <Info size={20} color="var(--primary-blue)" />;
      default:
        return <AlertTriangle size={20} color="var(--danger-color)" />;
    }
  };

  const obtenerColorBorde = () => {
    switch (tipo) {
      case 'success':
        return 'var(--success-color)';
      case 'info':
        return 'var(--primary-blue)';
      default:
        return 'var(--danger-color)';
    }
  };

  return (
    <div
      style={{
        position: 'fixed',
        bottom: '2rem',
        right: '2rem',
        background: '#182030',
        border: `1px solid ${obtenerColorBorde()}`,
        borderRadius: '12px',
        padding: '1rem 1.25rem',
        display: 'flex',
        alignItems: 'flex-start',
        gap: '0.75rem',
        maxWidth: '420px',
        boxShadow: '0 12px 36px rgba(0, 0, 0, 0.5)',
        zIndex: 9999,
        animation: 'fadeIn 0.3s ease-out',
      }}
    >
      <div style={{ marginTop: '2px' }}>{obtenerIcono()}</div>
      <div style={{ flex: 1 }}>
        <h4 style={{ fontSize: '0.95rem', fontWeight: 600, color: '#fff', marginBottom: '0.2rem' }}>
          {tipo === 'error' ? 'Aviso del Sistema' : tipo === 'success' ? 'Operación Exitosa' : 'Información'}
        </h4>
        <p style={{ fontSize: '0.85rem', color: 'var(--text-secondary)', lineHeight: 1.4 }}>{mensaje}</p>
      </div>
      <button
        onClick={alCerrar}
        style={{
          background: 'transparent',
          border: 'none',
          color: 'var(--text-secondary)',
          cursor: 'pointer',
          padding: '2px',
        }}
      >
        <X size={16} />
      </button>
    </div>
  );
};

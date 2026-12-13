import React, { useState } from 'react';
import { KeyRound, ShieldCheck, X } from 'lucide-react';
import { usarAutenticacion } from '../../contextos/ContextoAutenticacion';

interface PropiedadesModalCambiarContrasena {
  alCerrar: () => void;
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}

export const ModalCambiarContrasena: React.FC<PropiedadesModalCambiarContrasena> = ({
  alCerrar,
  mostrarNotificacion,
}) => {
  const { cambiarContrasena } = usarAutenticacion();
  const [contrasenaActual, setContrasenaActual] = useState('');
  const [contrasenaNueva, setContrasenaNueva] = useState('');
  const [confirmacion, setConfirmacion] = useState('');
  const [guardando, setGuardando] = useState(false);

  const manejarCambioContrasena = async (e: React.FormEvent) => {
    e.preventDefault();
    if (contrasenaNueva !== confirmacion) {
      mostrarNotificacion('La confirmación no coincide con la nueva contraseña.', 'error');
      return;
    }

    setGuardando(true);
    try {
      await cambiarContrasena(contrasenaActual, contrasenaNueva);
      mostrarNotificacion('Contraseña actualizada. Sus sesiones previas fueron revocadas por seguridad.', 'success');
      alCerrar();
    } catch (err: any) {
      mostrarNotificacion(err.message || 'No se pudo cambiar la contraseña.', 'error');
    } finally {
      setGuardando(false);
    }
  };

  return (
    <div
      style={{
        position: 'fixed',
        inset: 0,
        background: 'rgba(0, 0, 0, 0.7)',
        backdropFilter: 'blur(6px)',
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        zIndex: 9000,
        padding: '1rem',
      }}
    >
      <div className="glass-panel animate-fade-in" style={{ width: '100%', maxWidth: '420px', padding: '1.75rem' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.25rem' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <KeyRound size={20} color="var(--accent-color)" />
            <h3 style={{ color: '#fff', fontSize: '1.1rem', margin: 0 }}>Cambiar Contraseña</h3>
          </div>
          <button
            type="button"
            onClick={alCerrar}
            style={{ background: 'transparent', border: 'none', color: 'var(--text-secondary)', cursor: 'pointer' }}
          >
            <X size={18} />
          </button>
        </div>

        <p style={{ fontSize: '0.8rem', color: 'var(--text-secondary)', marginBottom: '1rem' }}>
          Al confirmar, tu clave se re-encriptará con PBKDF2-SHA256 (100.000 iteraciones) y se revocarán los tokens activos.
        </p>

        <form onSubmit={manejarCambioContrasena} style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
          <div className="form-group" style={{ marginBottom: 0 }}>
            <label className="form-label">Contraseña Actual</label>
            <input
              type="password"
              className="form-input"
              required
              value={contrasenaActual}
              onChange={(e) => setContrasenaActual(e.target.value)}
            />
          </div>

          <div className="form-group" style={{ marginBottom: 0 }}>
            <label className="form-label">Nueva Contraseña (8+ chars, Mayús, Minús, N°, Símbolo)</label>
            <input
              type="password"
              className="form-input"
              required
              placeholder="Ej: NuevaClave2026!"
              value={contrasenaNueva}
              onChange={(e) => setContrasenaNueva(e.target.value)}
            />
          </div>

          <div className="form-group" style={{ marginBottom: 0 }}>
            <label className="form-label">Confirmar Nueva Contraseña</label>
            <input
              type="password"
              className="form-input"
              required
              value={confirmacion}
              onChange={(e) => setConfirmacion(e.target.value)}
            />
          </div>

          <div style={{ display: 'flex', gap: '0.5rem', marginTop: '0.5rem' }}>
            <button type="submit" className="btn-primary" disabled={guardando} style={{ flex: 1 }}>
              <ShieldCheck size={16} />
              <span>{guardando ? 'Actualizando...' : 'Guardar Nueva Clave'}</span>
            </button>
            <button type="button" className="btn-secondary" onClick={alCerrar}>
              Cancelar
            </button>
          </div>
        </form>
      </div>
    </div>
  );
};

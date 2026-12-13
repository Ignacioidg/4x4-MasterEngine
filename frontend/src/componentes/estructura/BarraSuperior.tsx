import React, { useState } from 'react';
import { KeyRound, LogOut, ShieldCheck, User as UserIcon } from 'lucide-react';
import { usarAutenticacion } from '../../contextos/ContextoAutenticacion';
import { ModalCambiarContrasena } from '../autenticacion/ModalCambiarContrasena';

interface PropiedadesBarraSuperior {
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}

export const BarraSuperior: React.FC<PropiedadesBarraSuperior> = ({ mostrarNotificacion }) => {
  const { usuario, cerrarSesion } = usarAutenticacion();
  const [mostrarModalClave, setMostrarModalClave] = useState(false);

  const manejarCerrarSesion = async () => {
    await cerrarSesion();
    mostrarNotificacion('Sesión cerrada y token JWT revocado en el servidor.', 'info');
  };

  return (
    <>
      <header
        style={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          padding: '1.15rem 2rem',
          borderBottom: '1px solid var(--card-border)',
          background: 'rgba(11, 15, 25, 0.85)',
          backdropFilter: 'blur(12px)',
          position: 'sticky',
          top: 0,
          zIndex: 100,
          flexWrap: 'wrap',
          gap: '1rem',
        }}
      >
        <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
          <span style={{ fontSize: '1.8rem' }}>🛞</span>
          <div>
            <h1 style={{ fontSize: '1.35rem', fontWeight: 800, letterSpacing: '-0.02em', color: '#fff', margin: 0 }}>
              4x4 MasterEngine{' '}
              <span style={{ fontWeight: 400, fontSize: '0.9rem', color: 'var(--accent-color)' }}>4ME Core</span>
            </h1>
          </div>
        </div>

        {usuario && (
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
            <div
              style={{
                display: 'flex',
                alignItems: 'center',
                gap: '0.5rem',
                background: 'rgba(255, 255, 255, 0.04)',
                border: '1px solid var(--card-border)',
                borderRadius: '20px',
                padding: '0.35rem 0.85rem',
                fontSize: '0.85rem',
              }}
              title={`Permisos Composite activos: ${usuario.Permisos?.length || 0}`}
            >
              {usuario.Role === 'Administrador' ? (
                <ShieldCheck size={16} color="var(--accent-color)" />
              ) : (
                <UserIcon size={16} color="var(--primary-blue)" />
              )}
              <span style={{ color: '#fff', fontWeight: 600 }}>{usuario.Username}</span>
              <span
                style={{
                  color: usuario.Role === 'Administrador' ? 'var(--accent-color)' : 'var(--text-secondary)',
                  fontSize: '0.75rem',
                  textTransform: 'uppercase',
                  fontWeight: 700,
                }}
              >
                ({usuario.Role})
              </span>
              <span
                style={{
                  fontSize: '0.68rem',
                  background: 'rgba(34, 197, 94, 0.14)',
                  color: 'var(--success-color)',
                  padding: '0.1rem 0.45rem',
                  borderRadius: '10px',
                  fontWeight: 600,
                }}
              >
                {usuario.Permisos?.length || 0} permisos
              </span>
            </div>

            <button
              onClick={() => setMostrarModalClave(true)}
              className="btn-secondary"
              style={{ padding: '0.4rem 0.75rem', fontSize: '0.8rem' }}
              title="Cambiar contraseña de mi cuenta"
            >
              <KeyRound size={15} />
              <span>Clave</span>
            </button>

            <button
              onClick={manejarCerrarSesion}
              className="btn-secondary"
              style={{ padding: '0.4rem 0.85rem', fontSize: '0.8rem' }}
              title="Cerrar sesión y revocar JWT en servidor"
            >
              <LogOut size={15} />
              <span>Salir</span>
            </button>
          </div>
        )}
      </header>

      {mostrarModalClave && (
        <ModalCambiarContrasena
          alCerrar={() => setMostrarModalClave(false)}
          mostrarNotificacion={mostrarNotificacion}
        />
      )}
    </>
  );
};

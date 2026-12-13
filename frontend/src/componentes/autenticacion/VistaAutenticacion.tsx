import React, { useState } from 'react';
import {
  KeyRound,
  Lock,
  LogIn,
  Mail,
  ShieldCheck,
  User,
  UserPlus,
  CheckCircle2,
  XCircle,
  RefreshCw,
} from 'lucide-react';
import { usarAutenticacion } from '../../contextos/ContextoAutenticacion';
import { llamarApi } from '../../servicios/clienteApi';

interface PropiedadesVistaAutenticacion {
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}

type ModoFormulario = 'login' | 'registro' | 'recuperar';

export const VistaAutenticacion: React.FC<PropiedadesVistaAutenticacion> = ({ mostrarNotificacion }) => {
  const { iniciarSesion, registrarUsuario } = usarAutenticacion();
  const [modo, setModo] = useState<ModoFormulario>('login');

  const [nombreUsuario, setNombreUsuario] = useState('');
  const [email, setEmail] = useState('');
  const [contrasena, setContrasena] = useState('');
  const [cargando, setCargando] = useState(false);

  // Estado de recuperación de clave (T02)
  const [identificadorRecuperacion, setIdentificadorRecuperacion] = useState('');
  const [codigoRecibido, setCodigoRecibido] = useState('');
  const [codigoDemoVisible, setCodigoDemoVisible] = useState<string | null>(null);
  const [nuevaClaveRecuperacion, setNuevaClaveRecuperacion] = useState('');

  // Evaluación en vivo de política OWASP para registro o recuperación
  const evaluarFortaleza = (clave: string) => ({
    longitud: clave.length >= 8,
    mayuscula: /[A-Z]/.test(clave),
    minuscula: /[a-z]/.test(clave),
    numero: /[0-9]/.test(clave),
    simbolo: /[^A-Za-z0-9]/.test(clave),
  });

  const requisitosClave = evaluarFortaleza(modo === 'recuperar' ? nuevaClaveRecuperacion : contrasena);

  const manejarEnvioPrincipal = async (e: React.FormEvent) => {
    e.preventDefault();
    setCargando(true);
    try {
      if (modo === 'registro') {
        await registrarUsuario(nombreUsuario, email, contrasena);
        mostrarNotificacion('Cuenta creada con seguridad PBKDF2 y sesión iniciada.', 'success');
      } else {
        await iniciarSesion(nombreUsuario, contrasena);
        mostrarNotificacion('Sesión iniciada con éxito.', 'success');
      }
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error durante la autenticación', 'error');
    } finally {
      setCargando(false);
    }
  };

  const iniciarAccesoRapidoDemo = async (usuarioDemo: string, claveDemo: string) => {
    setNombreUsuario(usuarioDemo);
    setContrasena(claveDemo);
    setCargando(true);
    try {
      await iniciarSesion(usuarioDemo, claveDemo);
      mostrarNotificacion(`Sesión demo iniciada como '${usuarioDemo}'.`, 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error en acceso demo', 'error');
    } finally {
      setCargando(false);
    }
  };

  const solicitarCodigoRecuperacion = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!identificadorRecuperacion.trim()) return;
    setCargando(true);
    try {
      const resp = await llamarApi<{ Message: string; CodigoDemo?: string }>(
        '/auth/solicitar-recuperacion',
        'POST',
        { usernameOEmail: identificadorRecuperacion.trim() }
      );
      setCodigoDemoVisible(resp.CodigoDemo || null);
      mostrarNotificacion(resp.Message, 'info');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'No se pudo generar el código', 'error');
    } finally {
      setCargando(false);
    }
  };

  const confirmarNuevaClaveRecuperacion = async (e: React.FormEvent) => {
    e.preventDefault();
    setCargando(true);
    try {
      const resp = await llamarApi<{ Message: string }>('/auth/confirmar-recuperacion', 'POST', {
        usernameOEmail: identificadorRecuperacion.trim(),
        codigoRecuperacion: codigoRecibido.trim(),
        contrasenaNueva: nuevaClaveRecuperacion,
      });
      mostrarNotificacion(resp.Message, 'success');
      setCodigoDemoVisible(null);
      setCodigoRecibido('');
      setNuevaClaveRecuperacion('');
      setModo('login');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al restablecer contraseña', 'error');
    } finally {
      setCargando(false);
    }
  };

  const renderChecklistPolitica = () => {
    const reglas = [
      { ok: requisitosClave.longitud, texto: '8+ caracteres' },
      { ok: requisitosClave.mayuscula, texto: '1 mayúscula' },
      { ok: requisitosClave.minuscula, texto: '1 minúscula' },
      { ok: requisitosClave.numero, texto: '1 número' },
      { ok: requisitosClave.simbolo, texto: '1 símbolo (!@#$)' },
    ];
    return (
      <div
        style={{
          display: 'flex',
          flexWrap: 'wrap',
          gap: '0.4rem',
          marginTop: '0.5rem',
          padding: '0.5rem',
          background: 'rgba(255,255,255,0.03)',
          borderRadius: '8px',
          border: '1px solid var(--card-border)',
        }}
      >
        {reglas.map((r) => (
          <span
            key={r.texto}
            style={{
              display: 'inline-flex',
              alignItems: 'center',
              gap: '0.25rem',
              fontSize: '0.7rem',
              color: r.ok ? 'var(--success-color)' : 'var(--text-secondary)',
            }}
          >
            {r.ok ? <CheckCircle2 size={12} /> : <XCircle size={12} />}
            {r.texto}
          </span>
        ))}
      </div>
    );
  };

  return (
    <div
      style={{
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        minHeight: 'calc(100vh - 120px)',
        padding: '2rem',
      }}
    >
      <div className="glass-panel animate-fade-in" style={{ width: '100%', maxWidth: '460px', padding: '2.25rem' }}>
        <div style={{ textAlign: 'center', marginBottom: '1.75rem' }}>
          <div
            style={{
              width: '56px',
              height: '56px',
              borderRadius: '14px',
              background: 'rgba(249, 115, 22, 0.15)',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center',
              margin: '0 auto 1rem',
              color: 'var(--accent-color)',
            }}
          >
            {modo === 'registro' ? (
              <UserPlus size={28} />
            ) : modo === 'recuperar' ? (
              <RefreshCw size={28} />
            ) : (
              <Lock size={28} />
            )}
          </div>

          <h2 style={{ fontSize: '1.55rem', fontWeight: 700, color: '#fff' }}>
            {modo === 'registro'
              ? 'Crear Cuenta Segura'
              : modo === 'recuperar'
              ? 'Recuperar Contraseña'
              : 'Iniciar Sesión'}
          </h2>

          <p style={{ fontSize: '0.85rem', color: 'var(--text-secondary)', marginTop: '0.25rem' }}>
            {modo === 'registro'
              ? 'Rol asignado automáticamente: Usuario (Anti-Escalada)'
              : modo === 'recuperar'
              ? 'Validación con código temporal de 6 dígitos (15 min)'
              : 'Seguridad PBKDF2-SHA256 • JWT + Refresh Token • Composite'}
          </p>
        </div>

        {modo === 'recuperar' ? (
          <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
            <form onSubmit={solicitarCodigoRecuperacion}>
              <div className="form-group">
                <label className="form-label">Usuario o Correo Electrónico</label>
                <input
                  type="text"
                  className="form-input"
                  required
                  placeholder="Ej: user o user@4me.io"
                  value={identificadorRecuperacion}
                  onChange={(e) => setIdentificadorRecuperacion(e.target.value)}
                />
              </div>
              <button type="submit" className="btn-secondary" disabled={cargando} style={{ width: '100%' }}>
                <RefreshCw size={15} />
                <span>{cargando ? 'Generando...' : 'Generar Código de Recuperación'}</span>
              </button>
            </form>

            {codigoDemoVisible && (
              <div
                style={{
                  background: 'rgba(34, 197, 94, 0.1)',
                  border: '1px solid var(--success-color)',
                  borderRadius: '8px',
                  padding: '0.75rem',
                  fontSize: '0.8rem',
                  color: '#fff',
                }}
              >
                🔐 <strong>Código temporal (modo demostración):</strong>{' '}
                <span style={{ fontFamily: 'monospace', fontSize: '1rem', color: 'var(--accent-color)', fontWeight: 700 }}>
                  {codigoDemoVisible}
                </span>
              </div>
            )}

            <form onSubmit={confirmarNuevaClaveRecuperacion} style={{ borderTop: '1px solid var(--card-border)', paddingTop: '1rem' }}>
              <div className="form-group">
                <label className="form-label">Código de 6 Dígitos</label>
                <input
                  type="text"
                  className="form-input"
                  required
                  placeholder="Ej: 482910"
                  value={codigoRecibido}
                  onChange={(e) => setCodigoRecibido(e.target.value)}
                />
              </div>
              <div className="form-group">
                <label className="form-label">Nueva Contraseña Segura</label>
                <input
                  type="password"
                  className="form-input"
                  required
                  placeholder="Mínimo 8 caracteres fuertes"
                  value={nuevaClaveRecuperacion}
                  onChange={(e) => setNuevaClaveRecuperacion(e.target.value)}
                />
                {renderChecklistPolitica()}
              </div>
              <button type="submit" className="btn-primary" disabled={cargando} style={{ width: '100%' }}>
                <ShieldCheck size={16} />
                <span>Restablecer Contraseña</span>
              </button>
            </form>
          </div>
        ) : (
          <form onSubmit={manejarEnvioPrincipal}>
            <div className="form-group">
              <label className="form-label" htmlFor="campoUsuario">
                {modo === 'login' ? 'Usuario o Email' : 'Nombre de Usuario'}
              </label>
              <div style={{ position: 'relative' }}>
                <input
                  id="campoUsuario"
                  type="text"
                  className="form-input"
                  required
                  placeholder="Ej: admin o piloto_4x4"
                  value={nombreUsuario}
                  onChange={(e) => setNombreUsuario(e.target.value)}
                  style={{ paddingLeft: '2.25rem' }}
                />
                <User
                  size={16}
                  color="var(--text-secondary)"
                  style={{ position: 'absolute', left: '0.75rem', top: '50%', transform: 'translateY(-50%)' }}
                />
              </div>
            </div>

            {modo === 'registro' && (
              <div className="form-group">
                <label className="form-label" htmlFor="campoEmail">
                  Correo Electrónico
                </label>
                <div style={{ position: 'relative' }}>
                  <input
                    id="campoEmail"
                    type="email"
                    className="form-input"
                    required
                    placeholder="Ej: piloto@4me.io"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    style={{ paddingLeft: '2.25rem' }}
                  />
                  <Mail
                    size={16}
                    color="var(--text-secondary)"
                    style={{ position: 'absolute', left: '0.75rem', top: '50%', transform: 'translateY(-50%)' }}
                  />
                </div>
              </div>
            )}

            <div className="form-group">
              <label className="form-label" htmlFor="campoContrasena">
                Contraseña
              </label>
              <div style={{ position: 'relative' }}>
                <input
                  id="campoContrasena"
                  type="password"
                  className="form-input"
                  required
                  placeholder="••••••••"
                  value={contrasena}
                  onChange={(e) => setContrasena(e.target.value)}
                  style={{ paddingLeft: '2.25rem' }}
                />
                <KeyRound
                  size={16}
                  color="var(--text-secondary)"
                  style={{ position: 'absolute', left: '0.75rem', top: '50%', transform: 'translateY(-50%)' }}
                />
              </div>
              {modo === 'registro' && renderChecklistPolitica()}
            </div>

            <button
              type="submit"
              className="btn-primary"
              disabled={cargando}
              style={{ width: '100%', marginTop: '0.75rem', padding: '0.75rem' }}
            >
              {modo === 'registro' ? (
                <>
                  <UserPlus size={18} />
                  <span>{cargando ? 'Creando cuenta...' : 'Registrarse'}</span>
                </>
              ) : (
                <>
                  <LogIn size={18} />
                  <span>{cargando ? 'Verificando PBKDF2...' : 'Entrar a 4ME'}</span>
                </>
              )}
            </button>
          </form>
        )}

        {/* Botones de acceso rápido para exposición en vivo */}
        {modo === 'login' && (
          <div
            style={{
              marginTop: '1.25rem',
              paddingTop: '1rem',
              borderTop: '1px solid var(--card-border)',
            }}
          >
            <div style={{ fontSize: '0.72rem', color: 'var(--text-secondary)', marginBottom: '0.5rem', textAlign: 'center' }}>
              Acceso rápido para exposición (claves con política OWASP):
            </div>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.5rem' }}>
              <button
                type="button"
                className="btn-secondary"
                disabled={cargando}
                onClick={() => iniciarAccesoRapidoDemo('admin', 'Admin123!')}
                style={{ fontSize: '0.75rem', padding: '0.45rem' }}
              >
                <ShieldCheck size={14} color="var(--accent-color)" />
                <span>Demo Admin</span>
              </button>
              <button
                type="button"
                className="btn-secondary"
                disabled={cargando}
                onClick={() => iniciarAccesoRapidoDemo('user', 'User123!')}
                style={{ fontSize: '0.75rem', padding: '0.45rem' }}
              >
                <User size={14} color="var(--primary-blue)" />
                <span>Demo Usuario</span>
              </button>
            </div>
          </div>
        )}

        {/* Navegación entre modos */}
        <div
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            marginTop: '1.25rem',
            fontSize: '0.8rem',
            color: 'var(--text-secondary)',
            flexWrap: 'wrap',
            gap: '0.5rem',
          }}
        >
          {modo !== 'login' ? (
            <button
              type="button"
              onClick={() => setModo('login')}
              style={{ background: 'none', border: 'none', color: 'var(--accent-color)', cursor: 'pointer', fontWeight: 600 }}
            >
              ← Volver a Iniciar Sesión
            </button>
          ) : (
            <>
              <button
                type="button"
                onClick={() => setModo('registro')}
                style={{ background: 'none', border: 'none', color: 'var(--accent-color)', cursor: 'pointer', fontWeight: 600 }}
              >
                Crear nueva cuenta
              </button>
              <button
                type="button"
                onClick={() => setModo('recuperar')}
                style={{ background: 'none', border: 'none', color: 'var(--text-secondary)', cursor: 'pointer' }}
              >
                ¿Olvidaste tu clave?
              </button>
            </>
          )}
        </div>
      </div>
    </div>
  );
};

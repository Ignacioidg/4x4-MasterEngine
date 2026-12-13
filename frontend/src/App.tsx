import React, { useState } from 'react';
import { ProveedorAutenticacion, usarAutenticacion } from './contextos/ContextoAutenticacion';
import { ProveedorVehiculo, usarVehiculo } from './contextos/ContextoVehiculo';
import { BarraSuperior } from './componentes/estructura/BarraSuperior';
import { MenuLateral } from './componentes/estructura/MenuLateral';
import { VistaAutenticacion } from './componentes/autenticacion/VistaAutenticacion';
import { SolapaGaraje } from './componentes/garaje/SolapaGaraje';
import { SolapaTallerWorkbench } from './componentes/taller_workbench/SolapaTallerWorkbench';
import { SolapaMantenimiento } from './componentes/mantenimiento/SolapaMantenimiento';
import { SolapaAdministracion } from './componentes/administracion/SolapaAdministracion';
import { SolapaTienda } from './componentes/tienda/SolapaTienda';
import { SolapaReportes } from './componentes/reportes/SolapaReportes';
import { NotificacionToast } from './componentes/comunes/NotificacionToast';

interface PropiedadesLimiteError {
  children: React.ReactNode;
}

interface EstadoLimiteError {
  tieneError: boolean;
  error: Error | null;
}

class LimiteDeErroresVisuales extends React.Component<PropiedadesLimiteError, EstadoLimiteError> {
  constructor(props: PropiedadesLimiteError) {
    super(props);
    this.state = { tieneError: false, error: null };
  }

  static getDerivedStateFromError(error: Error): EstadoLimiteError {
    return { tieneError: true, error };
  }

  render() {
    if (this.state.tieneError) {
      return (
        <div style={{ padding: '3rem', textAlign: 'center', color: '#fff', maxWidth: '500px', margin: '4rem auto' }} className="glass-panel">
          <h3 style={{ color: 'var(--danger-color)', marginBottom: '0.75rem' }}>⚠️ Ocurrió un error visual</h3>
          <p style={{ color: 'var(--text-secondary)', fontSize: '0.9rem', marginBottom: '1.5rem' }}>
            {this.state.error?.message || 'Error al renderizar la pantalla.'}
          </p>
          <button
            className="btn-primary"
            onClick={() => {
              this.setState({ tieneError: false, error: null });
              window.location.reload();
            }}
          >
            Recargar Pantalla
          </button>
        </div>
      );
    }
    return this.props.children;
  }
}

const EstructuraPrincipal: React.FC<{
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}> = ({ mostrarNotificacion }) => {
  const { estaAutenticado } = usarAutenticacion();
  const { solapaActiva } = usarVehiculo();

  if (!estaAutenticado) {
    return <VistaAutenticacion mostrarNotificacion={mostrarNotificacion} />;
  }

  return (
    <div className="app-main-container">
      <MenuLateral />
      <main style={{ flex: 1, minWidth: 0 }}>
        <LimiteDeErroresVisuales>
          {solapaActiva === 'garaje' && <SolapaGaraje mostrarNotificacion={mostrarNotificacion} />}
          {solapaActiva === 'workbench' && <SolapaTallerWorkbench mostrarNotificacion={mostrarNotificacion} />}
          {solapaActiva === 'tienda' && <SolapaTienda mostrarNotificacion={mostrarNotificacion} />}
          {solapaActiva === 'mantenimiento' && <SolapaMantenimiento mostrarNotificacion={mostrarNotificacion} />}
          {solapaActiva === 'reportes' && <SolapaReportes />}
          {solapaActiva === 'administracion' && <SolapaAdministracion mostrarNotificacion={mostrarNotificacion} />}
        </LimiteDeErroresVisuales>
      </main>
    </div>
  );
};

export function App() {
  const [notificacion, setNotificacion] = useState<{
    mensaje: string;
    tipo: 'error' | 'success' | 'info';
  } | null>(null);

  const mostrarNotificacion = (mensaje: string, tipo: 'error' | 'success' | 'info' = 'error') => {
    setNotificacion({ mensaje, tipo });
  };

  return (
    <ProveedorAutenticacion>
      <ProveedorVehiculo>
        <div style={{ minHeight: '100vh', display: 'flex', flexDirection: 'column' }}>
          <BarraSuperior mostrarNotificacion={mostrarNotificacion} />
          <EstructuraPrincipal mostrarNotificacion={mostrarNotificacion} />
          {notificacion && (
            <NotificacionToast
              mensaje={notificacion.mensaje}
              tipo={notificacion.tipo}
              alCerrar={() => setNotificacion(null)}
            />
          )}
        </div>
      </ProveedorVehiculo>
    </ProveedorAutenticacion>
  );
}

export default App;

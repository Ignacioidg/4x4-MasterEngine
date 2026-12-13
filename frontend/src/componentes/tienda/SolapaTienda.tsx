import React, { useState, useEffect } from 'react';
import { Search, ShoppingBag, ExternalLink, Truck, AlertCircle, Car, Filter } from 'lucide-react';
import { usarVehiculo } from '../../contextos/ContextoVehiculo';
import { llamarApi } from '../../servicios/clienteApi';
import { PublicacionMercadoLibre, ResultadoBusquedaMercadoLibre } from '../../tipos/modelos';

interface PropiedadesSolapaTienda {
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}

const CATEGORIAS_RAPIDAS = [
  'Todos',
  'Pastillas de Freno',
  'Amortiguadores',
  'Neumáticos 4x4',
  'Malacate / Winch',
  'Snorkel',
  'Paragolpes Off-Road',
  'Faros LED Auxiliares',
  'Bloqueo de Diferencial',
];

export const SolapaTienda: React.FC<PropiedadesSolapaTienda> = ({ mostrarNotificacion }) => {
  const { vehiculoActivo, consultaTiendaPendiente, establecerConsultaTiendaPendiente } = usarVehiculo();

  const [terminoBusqueda, setTerminoBusqueda] = useState<string>(consultaTiendaPendiente || '');
  const [filtrarPorVehiculo, setFiltrarPorVehiculo] = useState<boolean>(true);
  const [cargando, setCargando] = useState<boolean>(false);
  const [resultados, setResultados] = useState<PublicacionMercadoLibre[]>([]);
  const [consultaEjecutada, setConsultaEjecutada] = useState<string>('');
  const [mensajeError, setMensajeError] = useState<string | null>(null);

  const buscarRepuestosEnMercadoLibre = async (termino: string, aplicarFiltroVehiculo: boolean) => {
    let consultaFinal = termino.trim();
    if (!consultaFinal) return;

    if (
      aplicarFiltroVehiculo &&
      vehiculoActivo &&
      !consultaFinal.toLowerCase().includes(vehiculoActivo.Modelo.toLowerCase())
    ) {
      consultaFinal = `${consultaFinal} ${vehiculoActivo.Marca} ${vehiculoActivo.Modelo}`;
    }

    setCargando(true);
    setMensajeError(null);
    try {
      const respuesta = await llamarApi<ResultadoBusquedaMercadoLibre>(
        `/store/search?q=${encodeURIComponent(consultaFinal)}&limit=24`
      );
      setResultados(respuesta.Results || []);
      setConsultaEjecutada(consultaFinal);

      if (respuesta.ErrorMessage) {
        setMensajeError(respuesta.ErrorMessage);
        mostrarNotificacion(respuesta.ErrorMessage, 'info');
      } else if ((respuesta.Results || []).length === 0) {
        mostrarNotificacion('No se encontraron publicaciones en Mercado Libre para este término.', 'info');
      }
    } catch (err: any) {
      setMensajeError(err.message || 'Error al conectar con Mercado Libre');
      setResultados([]);
      mostrarNotificacion('El servicio de Mercado Libre no está disponible en este momento.', 'error');
    } finally {
      setCargando(false);
    }
  };

  useEffect(() => {
    if (consultaTiendaPendiente) {
      setTerminoBusqueda(consultaTiendaPendiente);
      buscarRepuestosEnMercadoLibre(consultaTiendaPendiente, false);
      establecerConsultaTiendaPendiente('');
    } else if (resultados.length === 0 && vehiculoActivo) {
      const inicial = `Accesorios ${vehiculoActivo.Marca} ${vehiculoActivo.Modelo}`;
      setTerminoBusqueda(inicial);
      buscarRepuestosEnMercadoLibre(inicial, false);
    }
  }, [consultaTiendaPendiente]);

  const manejarEnvioBusqueda = (e: React.FormEvent) => {
    e.preventDefault();
    buscarRepuestosEnMercadoLibre(terminoBusqueda, filtrarPorVehiculo);
  };

  const seleccionarCategoriaRapida = (categoria: string) => {
    if (categoria === 'Todos') {
      const termino = vehiculoActivo
        ? `Repuestos 4x4 ${vehiculoActivo.Marca} ${vehiculoActivo.Modelo}`
        : 'Accesorios 4x4';
      setTerminoBusqueda(termino);
      buscarRepuestosEnMercadoLibre(termino, false);
    } else {
      setTerminoBusqueda(categoria);
      buscarRepuestosEnMercadoLibre(categoria, filtrarPorVehiculo);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <div className="glass-panel" style={{ padding: '1.5rem' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1.25rem', flexWrap: 'wrap', gap: '1rem' }}>
          <div>
            <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem', marginBottom: '0.25rem' }}>
              <ShoppingBag size={22} color="var(--accent-color)" />
              <h2 style={{ fontSize: '1.4rem', fontWeight: 700, color: '#fff', margin: 0 }}>
                Tienda Oficial de Repuestos y Accesorios 4x4
              </h2>
            </div>
            <p style={{ fontSize: '0.85rem', color: 'var(--text-secondary)', margin: 0 }}>
              Integrada mediante <strong>Patrón Adapter</strong> con Mercado Libre Argentina (OAuth 2.0 + catálogo de respaldo).
            </p>
          </div>

          {vehiculoActivo && (
            <div
              style={{
                display: 'flex',
                alignItems: 'center',
                gap: '0.5rem',
                background: 'rgba(249, 115, 22, 0.1)',
                border: '1px solid rgba(249, 115, 22, 0.3)',
                padding: '0.4rem 0.8rem',
                borderRadius: '8px',
                fontSize: '0.8rem',
              }}
            >
              <Car size={15} color="var(--accent-color)" />
              <span style={{ color: 'var(--text-secondary)' }}>Vehículo Activo:</span>
              <strong style={{ color: '#fff' }}>{vehiculoActivo.Marca} {vehiculoActivo.Modelo}</strong>
            </div>
          )}
        </div>

        <form onSubmit={manejarEnvioBusqueda} style={{ display: 'flex', gap: '0.75rem', marginBottom: '1rem' }}>
          <div style={{ position: 'relative', flex: 1 }}>
            <input
              type="text"
              className="form-input"
              placeholder="Buscar repuesto o accesorio (ej: Pastillas de freno, Malacate Warn)..."
              value={terminoBusqueda}
              onChange={(e) => setTerminoBusqueda(e.target.value)}
              style={{ paddingLeft: '2.5rem', fontSize: '0.95rem' }}
            />
            <Search size={18} color="var(--text-secondary)" style={{ position: 'absolute', left: '0.85rem', top: '50%', transform: 'translateY(-50%)' }} />
          </div>
          <button type="submit" className="btn-primary" disabled={cargando} style={{ padding: '0 1.5rem' }}>
            <Search size={16} />
            <span>{cargando ? 'Consultando...' : 'Buscar'}</span>
          </button>
        </form>

        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
          <div style={{ display: 'flex', gap: '0.4rem', flexWrap: 'wrap' }}>
            {CATEGORIAS_RAPIDAS.map((cat) => (
              <button
                key={cat}
                type="button"
                onClick={() => seleccionarCategoriaRapida(cat)}
                style={{
                  background: 'rgba(255, 255, 255, 0.04)',
                  border: '1px solid var(--card-border)',
                  color: 'var(--text-secondary)',
                  borderRadius: '20px',
                  padding: '0.3rem 0.75rem',
                  fontSize: '0.75rem',
                  cursor: 'pointer',
                }}
              >
                {cat}
              </button>
            ))}
          </div>

          {vehiculoActivo && (
            <label style={{ display: 'flex', alignItems: 'center', gap: '0.45rem', fontSize: '0.8rem', color: 'var(--text-secondary)', cursor: 'pointer' }}>
              <input
                type="checkbox"
                checked={filtrarPorVehiculo}
                onChange={(e) => setFiltrarPorVehiculo(e.target.checked)}
                style={{ cursor: 'pointer', accentColor: 'var(--accent-color)' }}
              />
              <span>Adaptar automáticamente a {vehiculoActivo.Modelo}</span>
            </label>
          )}
        </div>
      </div>

      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <div style={{ fontSize: '0.9rem', color: 'var(--text-secondary)' }}>
          {consultaEjecutada && (
            <span>
              Resultados para: <strong style={{ color: '#fff' }}>"{consultaEjecutada}"</strong> ({resultados.length} artículos)
            </span>
          )}
        </div>
      </div>

      {cargando ? (
        <div className="glass-panel" style={{ textAlign: 'center', padding: '4rem' }}>
          <ShoppingBag size={40} className="animate-spin" style={{ opacity: 0.4, marginBottom: '1rem', color: 'var(--accent-color)' }} />
          <h3 style={{ color: '#fff' }}>Buscando publicaciones en Mercado Libre...</h3>
        </div>
      ) : mensajeError ? (
        <div className="glass-panel" style={{ textAlign: 'center', padding: '3rem' }}>
          <AlertCircle size={40} style={{ color: 'var(--danger-color)', marginBottom: '0.75rem' }} />
          <p style={{ color: 'var(--text-secondary)' }}>{mensajeError}</p>
        </div>
      ) : resultados.length === 0 ? (
        <div className="glass-panel" style={{ textAlign: 'center', padding: '4rem' }}>
          <Filter size={40} style={{ opacity: 0.25, marginBottom: '0.75rem' }} />
          <h3 style={{ color: '#fff' }}>Sin publicaciones encontradas</h3>
        </div>
      ) : (
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(260px, 1fr))', gap: '1.25rem' }}>
          {resultados.map((item) => (
            <div
              key={item.Id}
              className="glass-panel"
              style={{ display: 'flex', flexDirection: 'column', justifyContent: 'space-between', padding: '1rem' }}
            >
              <div>
                <div style={{ height: '180px', background: '#fff', borderRadius: '8px', display: 'flex', alignItems: 'center', justifyContent: 'center', marginBottom: '0.85rem', overflow: 'hidden', position: 'relative' }}>
                  {item.Thumbnail ? (
                    <img src={item.Thumbnail} alt={item.Title} style={{ maxHeight: '160px', maxWidth: '100%', objectFit: 'contain' }} loading="lazy" />
                  ) : (
                    <ShoppingBag size={48} style={{ color: '#ccc' }} />
                  )}
                  {item.FreeShipping && (
                    <span style={{ position: 'absolute', top: '0.5rem', left: '0.5rem', background: '#16a34a', color: '#fff', fontSize: '0.65rem', fontWeight: 700, padding: '0.2rem 0.45rem', borderRadius: '4px', display: 'flex', alignItems: 'center', gap: '0.25rem' }}>
                      <Truck size={12} />
                      <span>Envío Gratis</span>
                    </span>
                  )}
                </div>
                <span style={{ fontSize: '0.65rem', background: 'rgba(255, 255, 255, 0.06)', color: 'var(--text-secondary)', padding: '0.15rem 0.4rem', borderRadius: '4px', display: 'inline-block', marginBottom: '0.35rem' }}>
                  {item.Condition}
                </span>
                <h4 style={{ fontSize: '0.88rem', fontWeight: 600, color: '#fff', lineHeight: 1.35, marginBottom: '0.65rem' }}>{item.Title}</h4>
              </div>

              <div>
                <div style={{ marginBottom: '0.85rem' }}>
                  <span style={{ fontSize: '1.35rem', fontWeight: 800, color: 'var(--accent-color)' }}>
                    $ {Math.round(item.Price).toLocaleString('es-AR')}
                  </span>
                  <span style={{ fontSize: '0.7rem', color: 'var(--text-secondary)', marginLeft: '0.35rem' }}>{item.CurrencyId}</span>
                </div>
                <a
                  href={item.Permalink}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="btn-primary"
                  style={{ textDecoration: 'none', display: 'flex', alignItems: 'center', justifyContent: 'center', gap: '0.4rem', width: '100%', padding: '0.55rem', fontSize: '0.8rem' }}
                >
                  <span>Ver en Mercado Libre</span>
                  <ExternalLink size={13} />
                </a>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
};

import React, { useState, useEffect } from 'react';
import {
  Bookmark,
  Check,
  Package,
  Plus,
  Trash2,
  Wrench,
  ShoppingBag,
  Pencil,
  Car,
  Layers,
  X,
  AlertTriangle,
  CheckCircle2,
  ShieldCheck,
} from 'lucide-react';
import { usarVehiculo } from '../../contextos/ContextoVehiculo';
import { ConfiguracionBuild } from '../../tipos/modelos';

interface PropiedadesSolapaWorkbench {
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}

export const SolapaTallerWorkbench: React.FC<PropiedadesSolapaWorkbench> = ({ mostrarNotificacion }) => {
  const {
    vehiculos,
    vehiculoActivo,
    seleccionarVehiculo,
    catalogoAccesorios,
    reglasCompatibilidad,
    configuracionesGuardadas,
    equiparAccesorio,
    desequiparAccesorio,
    guardarConfiguracion,
    cargarConfiguracion,
    renombrarConfiguracion,
    eliminarConfiguracion,
    obtenerTodasLasConfiguraciones,
    irATiendaConBusqueda,
  } = usarVehiculo();

  const [accesorioSeleccionadoId, setAccesorioSeleccionadoId] = useState<string>('');
  const [nombreBuild, setNombreBuild] = useState<string>('');
  const [equipando, setEquipando] = useState<boolean>(false);
  const [guardandoBuild, setGuardandoBuild] = useState<boolean>(false);
  const [cargandoBuildId, setCargandoBuildId] = useState<number | null>(null);
  const [confirmarEliminarBuildId, setConfirmarEliminarBuildId] = useState<number | null>(null);

  const [mostrarTodasLasBuilds, setMostrarTodasLasBuilds] = useState<boolean>(false);
  const [listaTodasLasBuilds, setListaTodasLasBuilds] = useState<ConfiguracionBuild[]>([]);

  const [editandoBuildId, setEditandoBuildId] = useState<number | null>(null);
  const [nuevoNombreBuild, setNuevoNombreBuild] = useState<string>('');

  const cargarListadoGlobalBuilds = async () => {
    try {
      const datos = await obtenerTodasLasConfiguraciones();
      setListaTodasLasBuilds(datos);
    } catch (err) {
      console.error(err);
    }
  };

  useEffect(() => {
    if (mostrarTodasLasBuilds) cargarListadoGlobalBuilds();
  }, [mostrarTodasLasBuilds]);

  if (vehiculos.length === 0) {
    return (
      <div className="glass-panel" style={{ textAlign: 'center', padding: '3.5rem 2rem' }}>
        <Wrench size={48} style={{ opacity: 0.3, marginBottom: '1rem', color: 'var(--accent-color)' }} />
        <h3 style={{ color: '#fff', marginBottom: '0.5rem' }}>No tenés camionetas registradas</h3>
        <p style={{ fontSize: '0.9rem', color: 'var(--text-secondary)' }}>
          Registrá primero un vehículo en Mi Garaje para armar configuraciones y validar compatibilidad.
        </p>
      </div>
    );
  }

  const manejarEquiparAccesorio = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!accesorioSeleccionadoId || !vehiculoActivo) return;

    setEquipando(true);
    try {
      await equiparAccesorio(parseInt(accesorioSeleccionadoId));
      setAccesorioSeleccionadoId('');
      mostrarNotificacion('Accesorio equipado y validado por el motor de reglas mecánicas.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error de compatibilidad mecánica', 'error');
    } finally {
      setEquipando(false);
    }
  };

  const manejarDesequiparAccesorio = async (accesorioId: number, nombre: string) => {
    try {
      await desequiparAccesorio(accesorioId);
      mostrarNotificacion(`Accesorio '${nombre}' desequipado.`, 'info');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al desequipar', 'error');
    }
  };

  const manejarGuardarBuild = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!nombreBuild.trim() || !vehiculoActivo) return;

    setGuardandoBuild(true);
    try {
      await guardarConfiguracion(nombreBuild.trim());
      setNombreBuild('');
      if (mostrarTodasLasBuilds) await cargarListadoGlobalBuilds();
      mostrarNotificacion('Build guardada exitosamente en SQL Server.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al guardar build', 'error');
    } finally {
      setGuardandoBuild(false);
    }
  };

  const manejarCargarBuild = async (buildId: number, nombre: string) => {
    if (!vehiculoActivo) return;
    setCargandoBuildId(buildId);
    try {
      await cargarConfiguracion(buildId);
      mostrarNotificacion(`Build '${nombre}' aplicada en ${vehiculoActivo.Marca} ${vehiculoActivo.Modelo}.`, 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al cargar build', 'error');
    } finally {
      setCargandoBuildId(null);
    }
  };

  const manejarRenombrarBuild = async (buildId: number) => {
    if (!nuevoNombreBuild.trim()) return;
    try {
      await renombrarConfiguracion(buildId, nuevoNombreBuild.trim());
      setEditandoBuildId(null);
      if (mostrarTodasLasBuilds) await cargarListadoGlobalBuilds();
      mostrarNotificacion('Nombre de la build actualizado.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al renombrar build', 'error');
    }
  };

  const manejarEliminarBuild = async (buildId: number) => {
    try {
      await eliminarConfiguracion(buildId);
      setConfirmarEliminarBuildId(null);
      if (mostrarTodasLasBuilds) await cargarListadoGlobalBuilds();
      mostrarNotificacion('Build eliminada.', 'info');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al eliminar build', 'error');
    }
  };

  const buscarAccesorioEnTienda = (nombreAccesorio: string) => {
    const consulta = vehiculoActivo
      ? `${nombreAccesorio} ${vehiculoActivo.Marca} ${vehiculoActivo.Modelo}`
      : nombreAccesorio;
    irATiendaConBusqueda(consulta);
  };

  const equipados = vehiculoActivo?.AccesoriosEquipados || [];
  const idsEquipados = new Set(equipados.map((a) => a.Id));
  const buildsMostradas = mostrarTodasLasBuilds ? listaTodasLasBuilds : configuracionesGuardadas;

  const idSeleccionadoNum = parseInt(accesorioSeleccionadoId) || 0;
  const accesorioPreview = catalogoAccesorios.find((a) => a.Id === idSeleccionadoNum);
  const reglasRelevantes = reglasCompatibilidad.filter(
    (r) => r.ComponenteOrigenId === idSeleccionadoNum || r.ComponenteDestinoId === idSeleccionadoNum
  );

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      {/* Selector superior de vehículo */}
      <div className="glass-panel" style={{ padding: '1rem 1.25rem' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.65rem' }}>
            <Car size={18} color="var(--accent-color)" />
            <span style={{ fontSize: '0.85rem', fontWeight: 600, color: '#fff' }}>Vehículo en Trabajo:</span>
          </div>

          <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
            {vehiculos.map((v) => {
              const seleccionado = vehiculoActivo?.Id === v.Id;
              return (
                <button
                  key={v.Id}
                  onClick={() => seleccionarVehiculo(v.Id)}
                  style={{
                    background: seleccionado ? 'var(--accent-color)' : 'rgba(255, 255, 255, 0.05)',
                    color: seleccionado ? '#fff' : 'var(--text-secondary)',
                    border: seleccionado ? '1px solid var(--accent-color)' : '1px solid var(--card-border)',
                    borderRadius: '8px',
                    padding: '0.4rem 0.8rem',
                    fontSize: '0.8rem',
                    fontWeight: seleccionado ? 700 : 500,
                    cursor: 'pointer',
                    display: 'flex',
                    alignItems: 'center',
                    gap: '0.4rem',
                  }}
                >
                  <span>{v.Marca} {v.Modelo}</span>
                  <span style={{ fontSize: '0.7rem', opacity: 0.8 }}>({v.Patente})</span>
                </button>
              );
            })}
          </div>
        </div>
      </div>

      {vehiculoActivo && (
        <>
          <div className="layout-grid-workbench">
            {/* Columna 1: Configuración Actual */}
            <div className="glass-panel">
              <div className="panel-header">
                <div className="panel-title">
                  <Package size={18} color="var(--accent-color)" />
                  <span>Configuración Actual de {vehiculoActivo.Marca} {vehiculoActivo.Modelo}</span>
                </div>
                <span
                  style={{
                    fontSize: '0.75rem',
                    background: 'rgba(249, 115, 22, 0.1)',
                    color: 'var(--accent-color)',
                    padding: '0.2rem 0.5rem',
                    borderRadius: '12px',
                    fontWeight: 700,
                  }}
                >
                  {equipados.length} partes instaladas
                </span>
              </div>

              <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem', minHeight: '180px' }}>
                {equipados.length === 0 ? (
                  <div style={{ textAlign: 'center', padding: '2.5rem 1rem', color: 'var(--text-secondary)' }}>
                    <Package size={36} style={{ opacity: 0.2, marginBottom: '0.5rem' }} />
                    <p style={{ fontSize: '0.85rem' }}>Esta camioneta está con configuración de fábrica (stock).</p>
                  </div>
                ) : (
                  equipados.map((acc) => (
                    <div
                      key={acc.Id}
                      style={{
                        background: 'rgba(255, 255, 255, 0.02)',
                        border: '1px solid var(--card-border)',
                        borderRadius: '10px',
                        padding: '0.85rem 1rem',
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                        gap: '0.75rem',
                        flexWrap: 'wrap',
                      }}
                    >
                      <div style={{ flex: 1, minWidth: '180px' }}>
                        <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '0.2rem' }}>
                          <span
                            style={{
                              fontSize: '0.65rem',
                              background: 'rgba(255, 255, 255, 0.08)',
                              padding: '0.15rem 0.4rem',
                              borderRadius: '4px',
                              color: 'var(--accent-color)',
                              fontWeight: 600,
                            }}
                          >
                            {acc.Categoria}
                          </span>
                          <h4 style={{ fontSize: '0.9rem', fontWeight: 600, color: '#fff', margin: 0 }}>{acc.Nombre}</h4>
                        </div>
                        <p style={{ fontSize: '0.75rem', color: 'var(--text-secondary)', margin: 0 }}>{acc.Descripcion}</p>
                      </div>

                      <div style={{ display: 'flex', alignItems: 'center', gap: '0.4rem' }}>
                        <button
                          className="btn-secondary"
                          onClick={() => buscarAccesorioEnTienda(acc.Nombre)}
                          style={{
                            padding: '0.35rem 0.65rem',
                            fontSize: '0.75rem',
                            background: 'rgba(255, 230, 0, 0.08)',
                            borderColor: 'rgba(255, 230, 0, 0.3)',
                            color: '#facc15',
                          }}
                        >
                          <ShoppingBag size={13} />
                          <span>Buscar en Tienda</span>
                        </button>
                        <button
                          className="btn-danger-icon"
                          onClick={() => manejarDesequiparAccesorio(acc.Id, acc.Nombre)}
                          style={{ padding: '0.35rem 0.5rem' }}
                          title="Desinstalar parte"
                        >
                          <Trash2 size={15} />
                        </button>
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>

            {/* Columna 2: Instalar Accesorio y Guardar Build */}
            <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
              <div className="glass-panel">
                <div className="panel-header">
                  <div className="panel-title">
                    <Plus size={18} color="var(--accent-color)" />
                    <span>Instalar Accesorio / Parte</span>
                  </div>
                </div>

                <form onSubmit={manejarEquiparAccesorio} style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
                  <div className="form-group" style={{ marginBottom: 0 }}>
                    <label className="form-label" htmlFor="selectorAccesorio">Catálogo de Componentes 4x4</label>
                    <select
                      id="selectorAccesorio"
                      className="form-select"
                      required
                      value={accesorioSeleccionadoId}
                      onChange={(e) => setAccesorioSeleccionadoId(e.target.value)}
                    >
                      <option value="">-- Seleccione una parte --</option>
                      {catalogoAccesorios.map((acc) => {
                        const yaEquipado = idsEquipados.has(acc.Id);
                        return (
                          <option key={acc.Id} value={acc.Id} disabled={yaEquipado}>
                            [{acc.Categoria}] {acc.Nombre} {yaEquipado ? '(Ya instalado)' : ''}
                          </option>
                        );
                      })}
                    </select>
                  </div>

                  {accesorioPreview && (
                    <div
                      style={{
                        background: 'rgba(255, 255, 255, 0.03)',
                        border: '1px solid var(--card-border)',
                        borderRadius: '10px',
                        padding: '0.85rem',
                        fontSize: '0.8rem',
                      }}
                    >
                      <div style={{ fontWeight: 600, color: '#fff', marginBottom: '0.25rem' }}>
                        📋 Ficha Técnica: {accesorioPreview.Nombre}
                      </div>
                      <p style={{ color: 'var(--text-secondary)', marginBottom: '0.6rem', fontSize: '0.78rem' }}>
                        {accesorioPreview.Descripcion || 'Componente off-road homologado.'}
                      </p>

                      {reglasRelevantes.length === 0 ? (
                        <div style={{ display: 'flex', alignItems: 'center', gap: '0.4rem', color: 'var(--success-color)', fontSize: '0.75rem' }}>
                          <ShieldCheck size={14} />
                          <span>Instalación directa (sin restricciones previas)</span>
                        </div>
                      ) : (
                        <div style={{ display: 'flex', flexDirection: 'column', gap: '0.35rem' }}>
                          {reglasCompatibilidad
                            .filter((r) => r.ComponenteOrigenId === idSeleccionadoNum)
                            .map((r) => {
                              const esRequisito = r.Tipo === 'Requisito' || r.Tipo === '1';
                              const destinoEquipado = idsEquipados.has(r.ComponenteDestinoId);
                              const cumple = esRequisito ? destinoEquipado : !destinoEquipado;
                              return (
                                <div
                                  key={r.Id}
                                  style={{
                                    display: 'flex',
                                    alignItems: 'center',
                                    gap: '0.4rem',
                                    fontSize: '0.75rem',
                                    color: cumple ? 'var(--success-color)' : 'var(--warning-color)',
                                  }}
                                >
                                  {cumple ? <CheckCircle2 size={13} /> : <AlertTriangle size={13} />}
                                  <span>
                                    {esRequisito
                                      ? `Requiere: ${r.ComponenteDestinoNombre} ${destinoEquipado ? '(Instalado ✓)' : '(Falta instalar)'}`
                                      : `Incompatible con: ${r.ComponenteDestinoNombre} ${destinoEquipado ? '(Conflicto activo ✗)' : '(Libre ✓)'}`}
                                  </span>
                                </div>
                              );
                            })}
                        </div>
                      )}
                    </div>
                  )}

                  <button type="submit" className="btn-primary" disabled={equipando || !accesorioSeleccionadoId} style={{ width: '100%' }}>
                    <Plus size={16} />
                    <span>{equipando ? 'Validando compatibilidad...' : 'Equipar en Vehículo'}</span>
                  </button>
                </form>
              </div>

              <div className="glass-panel">
                <div className="panel-header">
                  <div className="panel-title">
                    <Bookmark size={18} color="var(--accent-color)" />
                    <span>Guardar Build de Proyecto</span>
                  </div>
                </div>

                <form onSubmit={manejarGuardarBuild} style={{ display: 'flex', gap: '0.5rem' }}>
                  <input
                    type="text"
                    className="form-input"
                    required
                    placeholder="Ej: Setup Overland / Travesía"
                    value={nombreBuild}
                    onChange={(e) => setNombreBuild(e.target.value)}
                    style={{ flex: 1 }}
                  />
                  <button type="submit" className="btn-secondary" disabled={guardandoBuild || !nombreBuild.trim()}>
                    <Check size={16} />
                    <span>{guardandoBuild ? 'Guardando...' : 'Guardar'}</span>
                  </button>
                </form>
              </div>
            </div>
          </div>

          {/* Builds Guardadas */}
          <div className="glass-panel">
            <div className="panel-header">
              <div className="panel-title">
                <Layers size={18} color="var(--accent-color)" />
                <span>
                  {mostrarTodasLasBuilds
                    ? 'Todas las Builds del Garaje'
                    : `Builds Guardadas de ${vehiculoActivo.Marca} ${vehiculoActivo.Modelo}`}
                </span>
              </div>
              <button
                type="button"
                className="btn-secondary"
                onClick={() => setMostrarTodasLasBuilds(!mostrarTodasLasBuilds)}
                style={{ fontSize: '0.75rem', padding: '0.35rem 0.75rem' }}
              >
                {mostrarTodasLasBuilds ? 'Ver solo de este vehículo' : 'Mostrar todas las builds'}
              </button>
            </div>

            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(290px, 1fr))', gap: '1rem' }}>
              {buildsMostradas.length === 0 ? (
                <div style={{ gridColumn: '1 / -1', textAlign: 'center', padding: '2rem', color: 'var(--text-secondary)' }}>
                  No hay builds guardadas todavía.
                </div>
              ) : (
                buildsMostradas.map((b) => {
                  const renombrando = editandoBuildId === b.Id;
                  const confirmandoEliminar = confirmarEliminarBuildId === b.Id;
                  const accesoriosDeBuild = b.Accesorios || [];

                  return (
                    <div
                      key={b.Id}
                      style={{
                        background: 'rgba(255, 255, 255, 0.02)',
                        border: '1px solid var(--card-border)',
                        borderRadius: '12px',
                        padding: '1rem',
                        display: 'flex',
                        flexDirection: 'column',
                        justifyContent: 'space-between',
                        gap: '0.75rem',
                      }}
                    >
                      <div>
                        {renombrando ? (
                          <div style={{ display: 'flex', gap: '0.35rem', marginBottom: '0.5rem' }}>
                            <input
                              type="text"
                              className="form-input"
                              value={nuevoNombreBuild}
                              onChange={(e) => setNuevoNombreBuild(e.target.value)}
                              style={{ fontSize: '0.8rem', padding: '0.3rem 0.5rem' }}
                            />
                            <button className="btn-primary" onClick={() => manejarRenombrarBuild(b.Id)} style={{ padding: '0.3rem 0.6rem' }}>
                              <Check size={14} />
                            </button>
                            <button className="btn-secondary" onClick={() => setEditandoBuildId(null)} style={{ padding: '0.3rem 0.5rem' }}>
                              <X size={14} />
                            </button>
                          </div>
                        ) : (
                          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start' }}>
                            <h4 style={{ fontSize: '0.95rem', fontWeight: 600, color: '#fff', margin: 0 }}>{b.Nombre}</h4>
                            <button
                              onClick={() => {
                                setEditandoBuildId(b.Id);
                                setNuevoNombreBuild(b.Nombre);
                              }}
                              style={{ background: 'transparent', border: 'none', color: 'var(--text-secondary)', cursor: 'pointer' }}
                            >
                              <Pencil size={13} />
                            </button>
                          </div>
                        )}

                        <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginTop: '0.35rem', marginBottom: '0.6rem' }}>
                          <span style={{ fontSize: '0.7rem', background: 'rgba(249, 115, 22, 0.12)', color: 'var(--accent-color)', padding: '0.15rem 0.45rem', borderRadius: '4px', fontWeight: 600 }}>
                            {b.CantidadAccesorios ?? accesoriosDeBuild.length} partes
                          </span>
                          {b.Vehiculo && <span style={{ fontSize: '0.7rem', color: 'var(--text-secondary)' }}>• {b.Vehiculo}</span>}
                        </div>

                        {accesoriosDeBuild.length > 0 && (
                          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.35rem' }}>
                            {accesoriosDeBuild.map((a) => (
                              <span
                                key={a.Id}
                                style={{
                                  fontSize: '0.68rem',
                                  background: 'rgba(255, 255, 255, 0.05)',
                                  border: '1px solid rgba(255, 255, 255, 0.08)',
                                  color: '#e5e7eb',
                                  padding: '0.15rem 0.45rem',
                                  borderRadius: '4px',
                                }}
                              >
                                {a.Nombre}
                              </span>
                            ))}
                          </div>
                        )}
                      </div>

                      <div style={{ display: 'flex', gap: '0.5rem', borderTop: '1px solid var(--card-border)', paddingTop: '0.65rem' }}>
                        {confirmandoEliminar ? (
                          <>
                            <button
                              className="btn-primary"
                              onClick={() => manejarEliminarBuild(b.Id)}
                              style={{ flex: 1, padding: '0.35rem 0.5rem', fontSize: '0.75rem', background: 'var(--danger-color)' }}
                            >
                              Confirmar Eliminar
                            </button>
                            <button className="btn-secondary" onClick={() => setConfirmarEliminarBuildId(null)} style={{ padding: '0.35rem 0.6rem', fontSize: '0.75rem' }}>
                              Cancelar
                            </button>
                          </>
                        ) : (
                          <>
                            <button
                              className="btn-primary"
                              onClick={() => manejarCargarBuild(b.Id, b.Nombre)}
                              disabled={cargandoBuildId === b.Id}
                              style={{ flex: 1, padding: '0.4rem 0.65rem', fontSize: '0.75rem' }}
                            >
                              {cargandoBuildId === b.Id ? 'Cargando...' : '📥 Cargar en Vehículo'}
                            </button>
                            <button className="btn-danger-icon" onClick={() => setConfirmarEliminarBuildId(b.Id)} style={{ padding: '0.4rem 0.5rem' }}>
                              <Trash2 size={15} />
                            </button>
                          </>
                        )}
                      </div>
                    </div>
                  );
                })
              )}
            </div>
          </div>
        </>
      )}
    </div>
  );
};

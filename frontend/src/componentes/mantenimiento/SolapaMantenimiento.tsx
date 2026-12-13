import React, { useState } from 'react';
import {
  Activity,
  Compass,
  Mountain,
  Send,
  ShoppingBag,
  Wrench,
  Trash2,
  History,
  Car,
} from 'lucide-react';
import { usarVehiculo } from '../../contextos/ContextoVehiculo';

interface PropiedadesSolapaMantenimiento {
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}

const INFO_TERRENOS: Record<number, { etiqueta: string; icono: string; coeficiente: number; color: string }> = {
  1: { etiqueta: 'Asfalto', icono: '🛣️', coeficiente: 1.0, color: '#3b82f6' },
  3: { etiqueta: 'Arena / Médanos', icono: '🏖️', coeficiente: 1.5, color: '#eab308' },
  2: { etiqueta: 'Barro / Off-Road', icono: '🌧️', coeficiente: 2.0, color: '#f97316' },
  4: { etiqueta: 'Piedra / Extremo', icono: '🪨', coeficiente: 2.5, color: '#ef4444' },
};

export const SolapaMantenimiento: React.FC<PropiedadesSolapaMantenimiento> = ({ mostrarNotificacion }) => {
  const {
    vehiculos,
    vehiculoActivo,
    seleccionarVehiculo,
    registrarTrayecto,
    eliminarTrayecto,
    reiniciarDesgastePorService,
    irATiendaConBusqueda,
  } = usarVehiculo();

  const [kilometros, setKilometros] = useState<string>('');
  const [terreno, setTerreno] = useState<string>('1');
  const [registrando, setRegistrando] = useState<boolean>(false);
  const [reiniciandoId, setReiniciandoId] = useState<number | null>(null);
  const [eliminandoTrayectoId, setEliminandoTrayectoId] = useState<number | null>(null);

  if (vehiculos.length === 0) {
    return (
      <div className="glass-panel" style={{ textAlign: 'center', padding: '3rem' }}>
        <Compass size={48} style={{ opacity: 0.3, marginBottom: '1rem', color: 'var(--accent-color)' }} />
        <h3 style={{ color: '#fff', marginBottom: '0.5rem' }}>No tenés vehículos registrados</h3>
        <p style={{ fontSize: '0.9rem', color: 'var(--text-secondary)' }}>
          Registrá un vehículo en Mi Garaje para monitorear su desgaste mecánico y cargar travesías.
        </p>
      </div>
    );
  }

  const manejarRegistroTrayecto = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!kilometros || parseFloat(kilometros) <= 0) {
      mostrarNotificacion('Ingrese un kilometraje válido mayor a 0', 'error');
      return;
    }

    setRegistrando(true);
    try {
      await registrarTrayecto(parseFloat(kilometros), parseInt(terreno));
      setKilometros('');
      mostrarNotificacion('Trayecto registrado, odómetro y desgaste predictivo actualizados.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al registrar trayecto', 'error');
    } finally {
      setRegistrando(false);
    }
  };

  const manejarServiceComponente = async (componenteId: number, nombreComponente: string) => {
    setReiniciandoId(componenteId);
    try {
      await reiniciarDesgastePorService(componenteId);
      mostrarNotificacion(`Service registrado: '${nombreComponente}' restaurado a 0% de desgaste.`, 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al registrar service', 'error');
    } finally {
      setReiniciandoId(null);
    }
  };

  const manejarEliminarTrayecto = async (trayectoId: number, km: number) => {
    setEliminandoTrayectoId(trayectoId);
    try {
      await eliminarTrayecto(trayectoId);
      mostrarNotificacion(`Trayecto de ${km} km eliminado y desgaste revertido.`, 'info');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al eliminar trayecto', 'error');
    } finally {
      setEliminandoTrayectoId(null);
    }
  };

  const componentes = vehiculoActivo?.ComponentesDesgaste || [];
  const trayectos = [...(vehiculoActivo?.Trayectos || [])].sort(
    (a, b) => new Date(b.Fecha).getTime() - new Date(a.Fecha).getTime()
  );

  const kmPreview = parseFloat(kilometros) || 0;
  const infoTerrenoSeleccionado = INFO_TERRENOS[parseInt(terreno)] || INFO_TERRENOS[1];
  const kmEquivalentesPreview = kmPreview * infoTerrenoSeleccionado.coeficiente;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <div className="glass-panel" style={{ padding: '1rem 1.25rem' }}>
        <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', flexWrap: 'wrap', gap: '0.75rem' }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.65rem' }}>
            <Car size={18} color="var(--accent-color)" />
            <span style={{ fontSize: '0.85rem', fontWeight: 600, color: '#fff' }}>Monitoreando Telemetría de:</span>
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
                  }}
                >
                  {v.Marca} {v.Modelo} ({v.KilometrajeActual?.toLocaleString() || 0} km)
                </button>
              );
            })}
          </div>
        </div>
      </div>

      {vehiculoActivo && (
        <div className="layout-grid-maintenance">
          <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
            <div className="glass-panel" style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
              <div className="panel-header" style={{ marginBottom: 0 }}>
                <div>
                  <div className="panel-title">
                    <Activity size={20} color="var(--accent-color)" />
                    <span>Desgaste Predictivo ({vehiculoActivo.Marca} {vehiculoActivo.Modelo})</span>
                  </div>
                  <p style={{ fontSize: '0.8rem', color: 'var(--text-secondary)', marginTop: '0.2rem' }}>
                    Odómetro actual: <strong style={{ color: '#fff' }}>{vehiculoActivo.KilometrajeActual.toLocaleString()} km</strong> • Umbral crítico: ≥ 80%
                  </p>
                </div>
              </div>

              <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
                {componentes.map((comp) => {
                  const pct = comp.DesgasteAcumulado;
                  const critico = pct >= 80.0;
                  const autonomiaRestante = Math.max(0, comp.VidaUtilKmEquivalentes - comp.KilometrosSeverosAcumulados);
                  const colorBarra = critico ? 'var(--danger-color)' : pct >= 50.0 ? 'var(--warning-color)' : 'var(--success-color)';

                  return (
                    <div
                      key={comp.Id}
                      style={{
                        background: critico ? 'rgba(239, 68, 68, 0.06)' : 'rgba(255, 255, 255, 0.02)',
                        border: critico ? '1px solid var(--danger-color)' : '1px solid var(--card-border)',
                        borderRadius: '12px',
                        padding: '1.15rem 1.25rem',
                      }}
                    >
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '0.5rem', flexWrap: 'wrap', gap: '0.5rem' }}>
                        <span style={{ fontSize: '1rem', fontWeight: 600, color: '#fff' }}>{comp.Nombre}</span>
                        <span style={{ fontSize: '0.95rem', fontWeight: 700, color: colorBarra }}>
                          {pct.toFixed(1)}% {critico ? '⚠️ REEMPLAZO REQUERIDO' : ''}
                        </span>
                      </div>

                      <div style={{ width: '100%', height: '8px', background: 'rgba(0, 0, 0, 0.4)', borderRadius: '4px', overflow: 'hidden', marginBottom: '0.65rem' }}>
                        <div style={{ width: `${Math.min(pct, 100)}%`, height: '100%', backgroundColor: colorBarra, transition: 'width 0.5s ease' }} />
                      </div>

                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem', fontSize: '0.75rem', color: 'var(--text-secondary)' }}>
                        <div style={{ display: 'flex', gap: '1rem', flexWrap: 'wrap' }}>
                          <span>Km Severos: <strong style={{ color: '#fff' }}>{comp.KilometrosSeverosAcumulados.toFixed(0)} km</strong></span>
                          <span>Vida Útil: <strong>{comp.VidaUtilKmEquivalentes.toFixed(0)} km</strong></span>
                          <span>Autonomía Restante: <strong style={{ color: critico ? 'var(--danger-color)' : 'var(--success-color)' }}>{autonomiaRestante.toFixed(0)} km eq.</strong></span>
                        </div>

                        <div style={{ display: 'flex', gap: '0.5rem' }}>
                          {critico && (
                            <button
                              type="button"
                              className="btn-secondary"
                              onClick={() => irATiendaConBusqueda(`${comp.Nombre} ${vehiculoActivo.Marca} ${vehiculoActivo.Modelo}`)}
                              style={{ padding: '0.3rem 0.65rem', fontSize: '0.73rem', color: '#facc15', borderColor: 'rgba(250, 204, 21, 0.35)' }}
                            >
                              <ShoppingBag size={12} />
                              <span>Comprar Reemplazo</span>
                            </button>
                          )}
                          {pct > 0 && (
                            <button
                              type="button"
                              className="btn-secondary"
                              disabled={reiniciandoId === comp.Id}
                              onClick={() => manejarServiceComponente(comp.Id, comp.Nombre)}
                              style={{ padding: '0.3rem 0.65rem', fontSize: '0.73rem', color: 'var(--success-color)', borderColor: 'rgba(34, 197, 94, 0.35)' }}
                            >
                              <Wrench size={12} />
                              <span>{reiniciandoId === comp.Id ? 'Reiniciando...' : 'Registrar Service (0%)'}</span>
                            </button>
                          )}
                        </div>
                      </div>
                    </div>
                  );
                })}
              </div>
            </div>

            <div className="glass-panel">
              <div className="panel-header">
                <div className="panel-title">
                  <History size={18} color="var(--accent-color)" />
                  <span>Historial de Trayectos ({trayectos.length})</span>
                </div>
              </div>

              {trayectos.length === 0 ? (
                <div style={{ textAlign: 'center', padding: '2rem', color: 'var(--text-secondary)', fontSize: '0.85rem' }}>
                  Todavía no registraste trayectos para este vehículo.
                </div>
              ) : (
                <div style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem', maxHeight: '340px', overflowY: 'auto' }}>
                  {trayectos.map((t) => {
                    const codigoSuelo = t.Suelo ?? t.TipoSuelo ?? 1;
                    const meta = INFO_TERRENOS[codigoSuelo] || INFO_TERRENOS[1];
                    const equivKm = t.Kilometros * meta.coeficiente;
                    const fechaStr = new Date(t.Fecha).toLocaleString('es-AR', {
                      day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit',
                    });

                    return (
                      <div
                        key={t.Id}
                        style={{
                          background: 'rgba(255, 255, 255, 0.02)',
                          border: '1px solid var(--card-border)',
                          borderRadius: '10px',
                          padding: '0.75rem 1rem',
                          display: 'flex',
                          justifyContent: 'space-between',
                          alignItems: 'center',
                          gap: '0.75rem',
                        }}
                      >
                        <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
                          <span style={{ fontSize: '1.35rem' }}>{meta.icono}</span>
                          <div>
                            <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
                              <strong style={{ color: '#fff', fontSize: '0.9rem' }}>+{t.Kilometros.toLocaleString()} km reales</strong>
                              <span style={{ fontSize: '0.7rem', color: meta.color, fontWeight: 600 }}>
                                {meta.etiqueta} ({meta.coeficiente}x)
                              </span>
                            </div>
                            <div style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>
                              Impacto: <strong style={{ color: 'var(--accent-color)' }}>{equivKm.toFixed(0)} km eq.</strong> • {fechaStr}
                            </div>
                          </div>
                        </div>

                        <button
                          type="button"
                          className="btn-danger-icon"
                          disabled={eliminandoTrayectoId === t.Id}
                          onClick={() => manejarEliminarTrayecto(t.Id, t.Kilometros)}
                          title="Eliminar trayecto y revertir desgaste"
                        >
                          <Trash2 size={14} />
                        </button>
                      </div>
                    );
                  })}
                </div>
              )}
            </div>
          </div>

          <div className="glass-panel" style={{ height: 'fit-content' }}>
            <div className="panel-header">
              <div className="panel-title">
                <Mountain size={18} color="var(--accent-color)" />
                <span>Ingresar Ruta Realizada</span>
              </div>
            </div>

            <form onSubmit={manejarRegistroTrayecto} style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
              <div className="form-group">
                <label className="form-label" htmlFor="rutaKm">Kilómetros Recorridos (Reales)</label>
                <input
                  id="rutaKm"
                  type="number"
                  min="1"
                  step="any"
                  className="form-input"
                  required
                  placeholder="Ej: 150"
                  value={kilometros}
                  onChange={(e) => setKilometros(e.target.value)}
                />
              </div>

              <div className="form-group">
                <label className="form-label" htmlFor="rutaTerreno">Tipo de Terreno (Severidad)</label>
                <select id="rutaTerreno" className="form-select" required value={terreno} onChange={(e) => setTerreno(e.target.value)}>
                  <option value="1">🛣️ Asfalto / Ruta (Coeficiente: 1.0x)</option>
                  <option value="3">🏖️ Arena / Médanos (Coeficiente: 1.5x)</option>
                  <option value="2">🌧️ Barro / Huella (Coeficiente: 2.0x)</option>
                  <option value="4">🪨 Piedra / Roca Extrema (Coeficiente: 2.5x)</option>
                </select>
              </div>

              {kmPreview > 0 && (
                <div style={{ background: 'rgba(249, 115, 22, 0.08)', border: '1px solid rgba(249, 115, 22, 0.25)', borderRadius: '8px', padding: '0.75rem', fontSize: '0.8rem' }}>
                  <div style={{ color: 'var(--text-secondary)', marginBottom: '0.25rem' }}>Vista Previa de Impacto Severo:</div>
                  <div style={{ color: '#fff', fontWeight: 700, fontSize: '0.95rem' }}>
                    {kmPreview} km × {infoTerrenoSeleccionado.coeficiente} ={' '}
                    <span style={{ color: 'var(--accent-color)' }}>{kmEquivalentesPreview.toFixed(0)} km equivalentes</span>
                  </div>
                </div>
              )}

              <button type="submit" className="btn-primary" disabled={registrando} style={{ width: '100%' }}>
                <Send size={16} />
                <span>{registrando ? 'Calculando...' : 'Registrar Trayecto'}</span>
              </button>
            </form>
          </div>
        </div>
      )}
    </div>
  );
};

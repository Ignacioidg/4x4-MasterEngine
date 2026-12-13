import React, { useState, useEffect } from 'react';
import {
  AlertOctagon,
  Car,
  Calendar,
  Gauge,
  Plus,
  Sparkles,
  Tag,
  Search,
  Pencil,
  Trash2,
  Check,
  X,
  Compass,
  ShoppingBag,
} from 'lucide-react';
import { usarVehiculo } from '../../contextos/ContextoVehiculo';
import { llamarApi } from '../../servicios/clienteApi';
import { MarcaVehiculo, ModeloVehiculo, ResultadoDecodificarVin } from '../../tipos/modelos';

interface PropiedadesSolapaGaraje {
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}

export const SolapaGaraje: React.FC<PropiedadesSolapaGaraje> = ({ mostrarNotificacion }) => {
  const {
    vehiculos,
    vehiculoActivo,
    seleccionarVehiculo,
    crearVehiculo,
    actualizarVehiculo,
    eliminarVehiculo,
    irATiendaConBusqueda,
  } = usarVehiculo();

  // Estado del Catálogo Oficial NHTSA vPIC
  const [aniosDisponibles, setAniosDisponibles] = useState<number[]>([]);
  const [anioSeleccionado, setAnioSeleccionado] = useState<string>('');
  const [marcasDisponibles, setMarcasDisponibles] = useState<MarcaVehiculo[]>([]);
  const [marcaSeleccionada, setMarcaSeleccionada] = useState<string>('');
  const [modelosDisponibles, setModelosDisponibles] = useState<ModeloVehiculo[]>([]);
  const [modeloSeleccionado, setModeloSeleccionado] = useState<string>('');
  const [versionesDisponibles, setVersionesDisponibles] = useState<string[]>([]);
  const [versionSeleccionada, setVersionSeleccionada] = useState<string>('');
  const [traccionSeleccionada, setTraccionSeleccionada] = useState<string>('4WD / 4x4 (Alta y Baja)');
  const [patente, setPatente] = useState<string>('');
  const [kilometrajeInicial, setKilometrajeInicial] = useState<string>('');

  // Decodificador de Chasis VIN
  const [codigoVin, setCodigoVin] = useState<string>('');
  const [decodificandoVin, setDecodificandoVin] = useState<boolean>(false);

  // Estados de carga
  const [cargandoAnios, setCargandoAnios] = useState<boolean>(false);
  const [cargandoMarcas, setCargandoMarcas] = useState<boolean>(false);
  const [cargandoModelos, setCargandoModelos] = useState<boolean>(false);
  const [cargandoVersiones, setCargandoVersiones] = useState<boolean>(false);
  const [creandoVehiculo, setCreandoVehiculo] = useState<boolean>(false);

  // Edición de vehículo activo
  const [estaEditando, setEstaEditando] = useState<boolean>(false);
  const [patenteEdicion, setPatenteEdicion] = useState<string>('');
  const [kilometrajeEdicion, setKilometrajeEdicion] = useState<string>('');
  const [versionEdicion, setVersionEdicion] = useState<string>('');
  const [guardandoEdicion, setGuardandoEdicion] = useState<boolean>(false);
  const [confirmandoBaja, setConfirmandoBaja] = useState<boolean>(false);

  useEffect(() => {
    const cargarCatalogoInicial = async () => {
      setCargandoAnios(true);
      setCargandoMarcas(true);
      try {
        const [datosAnios, datosMarcas] = await Promise.all([
          llamarApi<number[]>('/catalog/years'),
          llamarApi<MarcaVehiculo[]>('/catalog/makes'),
        ]);
        setAniosDisponibles(datosAnios);
        setMarcasDisponibles(datosMarcas);
      } catch (err) {
        console.error('Error cargando catálogo inicial:', err);
      } finally {
        setCargandoAnios(false);
        setCargandoMarcas(false);
      }
    };

    cargarCatalogoInicial();
  }, []);

  useEffect(() => {
    if (vehiculoActivo) {
      setPatenteEdicion(vehiculoActivo.Patente);
      setKilometrajeEdicion(vehiculoActivo.KilometrajeActual?.toString() || '0');
      setVersionEdicion(vehiculoActivo.TrimId || '');
      setEstaEditando(false);
      setConfirmandoBaja(false);
    }
  }, [vehiculoActivo]);

  const buscarModelosNhtsa = async (anio: string, marca: string) => {
    if (!anio || !marca) {
      setModelosDisponibles([]);
      setModeloSeleccionado('');
      setVersionesDisponibles([]);
      setVersionSeleccionada('');
      return;
    }

    setCargandoModelos(true);
    try {
      const datos = await llamarApi<ModeloVehiculo[]>(
        `/catalog/models?year=${anio}&make=${encodeURIComponent(marca)}`
      );
      setModelosDisponibles(datos);
      setVersionesDisponibles([]);
      setVersionSeleccionada('');
      if (datos.length === 0) {
        mostrarNotificacion(`No se encontraron modelos NHTSA para ${marca} (${anio})`, 'info');
      }
    } catch {
      mostrarNotificacion('Error al consultar modelos en vivo desde NHTSA', 'error');
    } finally {
      setCargandoModelos(false);
    }
  };

  const buscarVersionesNhtsa = async (anio: string, marca: string, modelo: string) => {
    if (!anio || !marca || !modelo) {
      setVersionesDisponibles([]);
      setVersionSeleccionada('');
      return;
    }

    setCargandoVersiones(true);
    try {
      const datos = await llamarApi<string[]>(
        `/catalog/trims?year=${anio}&make=${encodeURIComponent(marca)}&model=${encodeURIComponent(modelo)}`
      );
      if (Array.isArray(datos) && datos.length > 0) {
        setVersionesDisponibles(datos);
        setVersionSeleccionada(datos[0]);
      } else {
        const respaldo = ['Base / Standard', 'XLT / Mid-Level', 'Limited / Premium', 'Off-Road / Rubicon / Raptor'];
        setVersionesDisponibles(respaldo);
        setVersionSeleccionada(respaldo[0]);
      }
    } catch {
      const respaldo = ['Base / Standard', 'XLT / Mid-Level', 'Limited / Premium', 'Off-Road / Rubicon / Raptor'];
      setVersionesDisponibles(respaldo);
      setVersionSeleccionada(respaldo[0]);
    } finally {
      setCargandoVersiones(false);
    }
  };

  const cambiarAnio = (anio: string) => {
    setAnioSeleccionado(anio);
    setModeloSeleccionado('');
    setVersionesDisponibles([]);
    setVersionSeleccionada('');
    if (marcaSeleccionada && anio) buscarModelosNhtsa(anio, marcaSeleccionada);
  };

  const cambiarMarca = (marca: string) => {
    setMarcaSeleccionada(marca);
    setModeloSeleccionado('');
    setVersionesDisponibles([]);
    setVersionSeleccionada('');
    if (anioSeleccionado && marca) buscarModelosNhtsa(anioSeleccionado, marca);
  };

  const cambiarModelo = (modelo: string) => {
    setModeloSeleccionado(modelo);
    if (anioSeleccionado && marcaSeleccionada && modelo) {
      buscarVersionesNhtsa(anioSeleccionado, marcaSeleccionada, modelo);
    }
  };

  const decodificarVinChasis = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!codigoVin.trim() || codigoVin.trim().length < 11) {
      mostrarNotificacion('Ingrese un VIN / Chasis válido (mínimo 11 caracteres)', 'error');
      return;
    }

    setDecodificandoVin(true);
    try {
      const resultado = await llamarApi<ResultadoDecodificarVin>(`/catalog/decode-vin/${codigoVin.trim()}`);
      if (resultado && resultado.Make) {
        if (resultado.Year) setAnioSeleccionado(resultado.Year.toString());

        const marcaCoincidente = marcasDisponibles.find(
          (m) => m.MakeName.toLowerCase() === resultado.Make.toLowerCase()
        );
        const marcaAUsar = marcaCoincidente ? marcaCoincidente.MakeName : resultado.Make;
        setMarcaSeleccionada(marcaAUsar);

        if (resultado.Year) await buscarModelosNhtsa(resultado.Year.toString(), marcaAUsar);
        setModeloSeleccionado(resultado.Model);

        if (resultado.Year && resultado.Model) {
          await buscarVersionesNhtsa(resultado.Year.toString(), marcaAUsar, resultado.Model);
        }

        if (resultado.Trim) setVersionSeleccionada(resultado.Trim);
        if (resultado.DriveType) {
          if (resultado.DriveType.toLowerCase().includes('4wd') || resultado.DriveType.includes('4x4')) {
            setTraccionSeleccionada('4WD / 4x4 (Alta y Baja)');
          } else if (resultado.DriveType.toLowerCase().includes('awd')) {
            setTraccionSeleccionada('AWD (Integral Permanente)');
          } else {
            setTraccionSeleccionada('4x2 (Tracción Simple)');
          }
        }

        mostrarNotificacion(`VIN decodificado: ${resultado.Make} ${resultado.Model} ${resultado.Year || ''}`, 'success');
      }
    } catch (err: any) {
      mostrarNotificacion(err.message || 'No se pudo decodificar el VIN', 'error');
    } finally {
      setDecodificandoVin(false);
    }
  };

  const registrarNuevoVehiculo = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!anioSeleccionado || !marcaSeleccionada || !modeloSeleccionado || !patente || !kilometrajeInicial) {
      mostrarNotificacion('Por favor complete todos los campos obligatorios', 'error');
      return;
    }

    setCreandoVehiculo(true);
    try {
      const especificacionVersion = `${versionSeleccionada || 'Base'} [${traccionSeleccionada}]`;
      await crearVehiculo({
        anio: parseInt(anioSeleccionado),
        marca: marcaSeleccionada,
        modelo: modeloSeleccionado,
        trimId: especificacionVersion,
        patente: patente.trim().toUpperCase(),
        kilometrajeInicial: parseFloat(kilometrajeInicial),
      });

      setAnioSeleccionado('');
      setMarcaSeleccionada('');
      setModeloSeleccionado('');
      setVersionesDisponibles([]);
      setVersionSeleccionada('');
      setPatente('');
      setKilometrajeInicial('');
      setCodigoVin('');
      mostrarNotificacion('Vehículo registrado en la base de datos SQL Server.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al registrar el vehículo', 'error');
    } finally {
      setCreandoVehiculo(false);
    }
  };

  const guardarModificacionVehiculo = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!vehiculoActivo) return;

    setGuardandoEdicion(true);
    try {
      await actualizarVehiculo(vehiculoActivo.Id, {
        patente: patenteEdicion.trim().toUpperCase(),
        kilometrajeActual: parseFloat(kilometrajeEdicion),
        trimId: versionEdicion.trim(),
      });
      setEstaEditando(false);
      mostrarNotificacion('Vehículo actualizado con éxito.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al actualizar vehículo', 'error');
    } finally {
      setGuardandoEdicion(false);
    }
  };

  const confirmarEliminarVehiculo = async () => {
    if (!vehiculoActivo) return;
    try {
      await eliminarVehiculo(vehiculoActivo.Id);
      setConfirmandoBaja(false);
      mostrarNotificacion('Vehículo eliminado con éxito.', 'info');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al eliminar vehículo', 'error');
    }
  };

  const componentesCriticos =
    vehiculoActivo?.ComponentesDesgaste?.filter((c) => c.DesgasteAcumulado >= 80.0) || [];

  return (
    <div className="layout-grid-dashboard">
      <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
        {/* Lista de Vehículos */}
        <div className="glass-panel">
          <div className="panel-header">
            <div className="panel-title">
              <Car size={18} color="var(--accent-color)" />
              <span>Mis Vehículos</span>
            </div>
            <span
              style={{
                fontSize: '0.75rem',
                background: 'rgba(255, 255, 255, 0.06)',
                padding: '0.2rem 0.5rem',
                borderRadius: '12px',
                color: 'var(--text-secondary)',
              }}
            >
              {vehiculos.length}
            </span>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem', maxHeight: '240px', overflowY: 'auto' }}>
            {vehiculos.length === 0 ? (
              <div style={{ textAlign: 'center', padding: '1.5rem', color: 'var(--text-secondary)', fontSize: '0.85rem' }}>
                No tenés vehículos registrados aún.
              </div>
            ) : (
              vehiculos.map((v) => {
                const seleccionado = vehiculoActivo?.Id === v.Id;
                return (
                  <div
                    key={v.Id}
                    onClick={() => seleccionarVehiculo(v.Id)}
                    style={{
                      background: seleccionado ? 'rgba(249, 115, 22, 0.12)' : 'rgba(255, 255, 255, 0.02)',
                      border: seleccionado ? '1px solid var(--accent-color)' : '1px solid var(--card-border)',
                      borderRadius: '10px',
                      padding: '0.85rem 1rem',
                      cursor: 'pointer',
                      transition: 'all 0.2s',
                    }}
                  >
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                      <h4 style={{ fontSize: '0.95rem', fontWeight: 600, color: seleccionado ? 'var(--accent-color)' : '#fff' }}>
                        {v.Marca} {v.Modelo}
                      </h4>
                      <span
                        style={{
                          fontSize: '0.7rem',
                          background: 'rgba(0,0,0,0.3)',
                          padding: '0.15rem 0.4rem',
                          borderRadius: '4px',
                          color: 'var(--text-secondary)',
                        }}
                      >
                        {v.Anio}
                      </span>
                    </div>
                    <div style={{ fontSize: '0.75rem', color: 'var(--text-secondary)', marginTop: '0.35rem' }}>
                      Patente: <strong style={{ color: '#fff' }}>{v.Patente}</strong> | Km: {v.KilometrajeActual?.toLocaleString() || '0'}
                    </div>
                    {v.TrimId && (
                      <div style={{ fontSize: '0.7rem', color: 'var(--accent-color)', marginTop: '0.2rem', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                        {v.TrimId}
                      </div>
                    )}
                  </div>
                );
              })
            )}
          </div>
        </div>

        {/* Alta de Vehículo (NHTSA vPIC API) */}
        <div className="glass-panel">
          <div className="panel-header">
            <div className="panel-title">
              <Plus size={18} color="var(--accent-color)" />
              <span>Agregar Vehículo</span>
            </div>
            <span
              style={{
                fontSize: '0.65rem',
                background: 'rgba(34, 197, 94, 0.12)',
                color: 'var(--success-color)',
                padding: '0.15rem 0.45rem',
                borderRadius: '4px',
                fontWeight: 700,
              }}
            >
              NHTSA vPIC Live
            </span>
          </div>

          <div
            style={{
              background: 'rgba(255, 255, 255, 0.02)',
              border: '1px solid var(--card-border)',
              borderRadius: '8px',
              padding: '0.75rem',
              marginBottom: '1rem',
            }}
          >
            <span style={{ fontSize: '0.75rem', color: 'var(--text-secondary)', display: 'block', marginBottom: '0.4rem' }}>
              ⚡ Autocompletar con VIN / Chasis (Opcional):
            </span>
            <div style={{ display: 'flex', gap: '0.4rem' }}>
              <input
                type="text"
                className="form-input"
                placeholder="17 dígitos de chasis"
                value={codigoVin}
                onChange={(e) => setCodigoVin(e.target.value.toUpperCase())}
                style={{ fontSize: '0.8rem', padding: '0.45rem 0.65rem' }}
              />
              <button
                type="button"
                className="btn-secondary"
                onClick={decodificarVinChasis}
                disabled={decodificandoVin}
                style={{ padding: '0.45rem 0.75rem', fontSize: '0.75rem' }}
              >
                <Search size={13} />
                <span>{decodificandoVin ? '...' : 'Decodificar'}</span>
              </button>
            </div>
          </div>

          <form onSubmit={registrarNuevoVehiculo}>
            <div className="form-group">
              <label className="form-label" htmlFor="vehAnio">Año</label>
              <select
                id="vehAnio"
                className="form-select"
                required
                value={anioSeleccionado}
                onChange={(e) => cambiarAnio(e.target.value)}
                disabled={cargandoAnios}
              >
                <option value="">{cargandoAnios ? 'Cargando años...' : '-- Seleccione Año --'}</option>
                {aniosDisponibles.map((y) => (
                  <option key={y} value={y}>{y}</option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="vehMarca">Marca</label>
              <select
                id="vehMarca"
                className="form-select"
                required
                disabled={cargandoMarcas}
                value={marcaSeleccionada}
                onChange={(e) => cambiarMarca(e.target.value)}
              >
                <option value="">{cargandoMarcas ? 'Cargando marcas...' : '-- Seleccione Marca --'}</option>
                {marcasDisponibles.map((m) => (
                  <option key={m.MakeId} value={m.MakeName}>{m.MakeName}</option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="vehModelo">Modelo (NHTSA Live)</label>
              <select
                id="vehModelo"
                className="form-select"
                required
                disabled={!anioSeleccionado || !marcaSeleccionada || cargandoModelos}
                value={modeloSeleccionado}
                onChange={(e) => cambiarModelo(e.target.value)}
              >
                <option value="">
                  {cargandoModelos
                    ? 'Consultando API oficial de NHTSA...'
                    : !anioSeleccionado || !marcaSeleccionada
                    ? 'Seleccione Año y Marca primero'
                    : modelosDisponibles.length === 0
                    ? 'Sin modelos encontrados'
                    : '-- Seleccione Modelo --'}
                </option>
                {modelosDisponibles.map((m, idx) => (
                  <option key={`${m.ModelId}-${idx}`} value={m.ModelName}>{m.ModelName}</option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="vehTrimSelect">Versión / Trim (NHTSA)</label>
              <select
                id="vehTrimSelect"
                className="form-select"
                required
                disabled={!modeloSeleccionado || cargandoVersiones}
                value={versionSeleccionada}
                onChange={(e) => setVersionSeleccionada(e.target.value)}
              >
                <option value="">
                  {cargandoVersiones
                    ? 'Obteniendo versiones...'
                    : !modeloSeleccionado
                    ? 'Seleccione Modelo primero'
                    : '-- Seleccione Versión --'}
                </option>
                {versionesDisponibles.map((t, idx) => (
                  <option key={`${t}-${idx}`} value={t}>{t}</option>
                ))}
              </select>
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="vehTraccion">Tipo de Tracción</label>
              <select
                id="vehTraccion"
                className="form-select"
                required
                value={traccionSeleccionada}
                onChange={(e) => setTraccionSeleccionada(e.target.value)}
              >
                <option value="4WD / 4x4 (Alta y Baja)">🛞 4WD / 4x4 (Part-Time con Reductora)</option>
                <option value="AWD (Integral Permanente)">⚙️ AWD (Tracción Integral Permanente)</option>
                <option value="4x2 Tracción Trasera (RWD)">🚗 4x2 Tracción Trasera (RWD)</option>
                <option value="4x2 Tracción Delantera (FWD)">🚗 4x2 Tracción Delantera (FWD)</option>
              </select>
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="vehPatente">Patente</label>
              <input
                id="vehPatente"
                type="text"
                className="form-input"
                required
                placeholder="Ej: AE987CD"
                value={patente}
                onChange={(e) => setPatente(e.target.value)}
              />
            </div>

            <div className="form-group">
              <label className="form-label" htmlFor="vehKilometrajeInicial">Kilometraje Inicial</label>
              <input
                id="vehKilometrajeInicial"
                type="number"
                min="0"
                className="form-input"
                required
                placeholder="Ej: 45000"
                value={kilometrajeInicial}
                onChange={(e) => setKilometrajeInicial(e.target.value)}
              />
            </div>

            <button type="submit" className="btn-primary" disabled={creandoVehiculo} style={{ width: '100%', marginTop: '0.5rem' }}>
              <Plus size={16} />
              <span>{creandoVehiculo ? 'Registrando...' : 'Guardar Vehículo'}</span>
            </button>
          </form>
        </div>
      </div>

      {/* Columna 2: Resumen del Vehículo Activo */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
        <div className="glass-panel" style={{ minHeight: '400px' }}>
          {vehiculoActivo ? (
            <div className="animate-fade-in">
              <div
                style={{
                  display: 'flex',
                  justifyContent: 'space-between',
                  alignItems: 'flex-start',
                  borderBottom: '1px solid var(--card-border)',
                  paddingBottom: '1.25rem',
                  marginBottom: '1.25rem',
                  flexWrap: 'wrap',
                  gap: '1rem',
                }}
              >
                <div>
                  <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '0.25rem' }}>
                    <span style={{ fontSize: '1.4rem' }}>🛞</span>
                    <h2 style={{ fontSize: '1.6rem', fontWeight: 700, color: '#fff', margin: 0 }}>
                      {vehiculoActivo.Marca} {vehiculoActivo.Modelo}
                    </h2>
                  </div>

                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: '1rem', fontSize: '0.85rem', color: 'var(--text-secondary)', marginTop: '0.5rem' }}>
                    <span style={{ display: 'flex', alignItems: 'center', gap: '0.35rem' }}>
                      <Calendar size={14} color="var(--accent-color)" />
                      Año: <strong style={{ color: '#fff' }}>{vehiculoActivo.Anio}</strong>
                    </span>
                    <span>•</span>
                    <span style={{ display: 'flex', alignItems: 'center', gap: '0.35rem' }}>
                      <Tag size={14} color="var(--accent-color)" />
                      Patente: <strong style={{ color: '#fff' }}>{vehiculoActivo.Patente}</strong>
                    </span>
                    <span>•</span>
                    <span style={{ display: 'flex', alignItems: 'center', gap: '0.35rem' }}>
                      <Gauge size={14} color="var(--accent-color)" />
                      Km Actual: <strong style={{ color: '#fff' }}>{vehiculoActivo.KilometrajeActual?.toLocaleString() || '0'} km</strong>
                    </span>
                  </div>

                  {vehiculoActivo.TrimId && (
                    <div style={{ fontSize: '0.85rem', color: 'var(--accent-color)', fontWeight: 600, marginTop: '0.4rem', display: 'flex', alignItems: 'center', gap: '0.35rem' }}>
                      <Compass size={14} />
                      <span>{vehiculoActivo.TrimId}</span>
                    </div>
                  )}
                </div>

                <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-end', gap: '0.75rem' }}>
                  <div style={{ display: 'flex', gap: '0.5rem' }}>
                    <button
                      className="btn-secondary"
                      onClick={() => setEstaEditando(!estaEditando)}
                      style={{ padding: '0.4rem 0.75rem', fontSize: '0.8rem' }}
                    >
                      <Pencil size={14} />
                      <span>{estaEditando ? 'Cancelar' : 'Editar'}</span>
                    </button>

                    {confirmandoBaja ? (
                      <>
                        <button
                          className="btn-primary"
                          onClick={confirmarEliminarVehiculo}
                          style={{ padding: '0.4rem 0.65rem', fontSize: '0.75rem', background: 'var(--danger-color)' }}
                        >
                          Confirmar Baja
                        </button>
                        <button
                          className="btn-secondary"
                          onClick={() => setConfirmandoBaja(false)}
                          style={{ padding: '0.4rem 0.5rem', fontSize: '0.75rem' }}
                        >
                          <X size={14} />
                        </button>
                      </>
                    ) : (
                      <button
                        className="btn-danger-icon"
                        onClick={() => setConfirmandoBaja(true)}
                        style={{ padding: '0.4rem 0.6rem' }}
                        title="Eliminar vehículo"
                      >
                        <Trash2 size={16} />
                      </button>
                    )}
                  </div>

                  <div
                    style={{
                      background: 'rgba(249, 115, 22, 0.1)',
                      border: '1px solid rgba(249, 115, 22, 0.25)',
                      borderRadius: '8px',
                      padding: '0.35rem 0.75rem',
                    }}
                  >
                    <span style={{ fontSize: '0.7rem', color: 'var(--text-secondary)', textTransform: 'uppercase', fontWeight: 600 }}>
                      Accesorios: <strong style={{ color: 'var(--accent-color)' }}>{vehiculoActivo.AccesoriosEquipados?.length || 0}</strong>
                    </span>
                  </div>
                </div>
              </div>

              {estaEditando && (
                <div
                  style={{
                    background: 'rgba(249, 115, 22, 0.05)',
                    border: '1px solid var(--accent-color)',
                    borderRadius: '12px',
                    padding: '1.25rem',
                    marginBottom: '1.5rem',
                  }}
                  className="animate-fade-in"
                >
                  <form onSubmit={guardarModificacionVehiculo} style={{ display: 'grid', gridTemplateColumns: '1fr 1fr 1fr auto', gap: '0.75rem', alignItems: 'flex-end' }}>
                    <div className="form-group" style={{ marginBottom: 0 }}>
                      <label className="form-label">Patente</label>
                      <input type="text" className="form-input" required value={patenteEdicion} onChange={(e) => setPatenteEdicion(e.target.value)} />
                    </div>
                    <div className="form-group" style={{ marginBottom: 0 }}>
                      <label className="form-label">Kilometraje Actual</label>
                      <input type="number" min="0" className="form-input" required value={kilometrajeEdicion} onChange={(e) => setKilometrajeEdicion(e.target.value)} />
                    </div>
                    <div className="form-group" style={{ marginBottom: 0 }}>
                      <label className="form-label">Versión / Tracción</label>
                      <input type="text" className="form-input" value={versionEdicion} onChange={(e) => setVersionEdicion(e.target.value)} />
                    </div>
                    <button type="submit" className="btn-primary" disabled={guardandoEdicion} style={{ padding: '0.65rem 1rem' }}>
                      <Check size={16} />
                      <span>{guardandoEdicion ? 'Guardando...' : 'Guardar'}</span>
                    </button>
                  </form>
                </div>
              )}

              {componentesCriticos.length > 0 && (
                <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem', marginBottom: '1.5rem' }}>
                  {componentesCriticos.map((comp) => (
                    <div
                      key={comp.Id}
                      style={{
                        background: 'rgba(239, 68, 68, 0.15)',
                        border: '1px solid var(--danger-color)',
                        borderRadius: '10px',
                        padding: '0.85rem 1.25rem',
                        display: 'flex',
                        alignItems: 'center',
                        justifyContent: 'space-between',
                        gap: '0.75rem',
                        flexWrap: 'wrap',
                        color: 'var(--danger-color)',
                      }}
                    >
                      <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
                        <AlertOctagon size={22} style={{ flexShrink: 0 }} />
                        <div style={{ fontSize: '0.9rem' }}>
                          <strong>⚠️ MANTENIMIENTO CRÍTICO:</strong> El componente <strong>{comp.Nombre}</strong> alcanzó un{' '}
                          <strong>{comp.DesgasteAcumulado.toFixed(1)}%</strong> de desgaste.
                        </div>
                      </div>

                      <button
                        type="button"
                        className="btn-primary"
                        onClick={() => irATiendaConBusqueda(`${comp.Nombre} ${vehiculoActivo.Marca} ${vehiculoActivo.Modelo}`)}
                        style={{ padding: '0.4rem 0.8rem', fontSize: '0.8rem' }}
                      >
                        <ShoppingBag size={14} />
                        <span>Buscar reemplazo en Mercado Libre</span>
                      </button>
                    </div>
                  ))}
                </div>
              )}

              <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(240px, 1fr))', gap: '1rem', marginTop: '1.5rem' }}>
                <div style={{ background: 'rgba(255, 255, 255, 0.02)', border: '1px solid var(--card-border)', borderRadius: '12px', padding: '1.25rem' }}>
                  <h4 style={{ fontSize: '0.95rem', fontWeight: 600, color: '#fff', display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '0.5rem' }}>
                    <Sparkles size={16} color="var(--accent-color)" />
                    Taller Workbench (Patrón Strategy)
                  </h4>
                  <p style={{ fontSize: '0.85rem', color: 'var(--text-secondary)', lineHeight: 1.5 }}>
                    Equipá neumáticos todoterreno, suspensiones y malacates validados por el motor de reglas mecánicas sin romper la compatibilidad de tu vehículo.
                  </p>
                </div>

                <div style={{ background: 'rgba(255, 255, 255, 0.02)', border: '1px solid var(--card-border)', borderRadius: '12px', padding: '1.25rem' }}>
                  <h4 style={{ fontSize: '0.95rem', fontWeight: 600, color: '#fff', display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '0.5rem' }}>
                    <Gauge size={16} color="var(--primary-blue)" />
                    Route Tracker & Telemetría
                  </h4>
                  <p style={{ fontSize: '0.85rem', color: 'var(--text-secondary)', lineHeight: 1.5 }}>
                    Registrá kilómetros en Asfalto, Arena, Barro o Piedra para calcular el desgaste predictivo acumulado y registrar services al 0%.
                  </p>
                </div>
              </div>
            </div>
          ) : (
            <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', minHeight: '300px', color: 'var(--text-secondary)' }}>
              <Car size={48} style={{ opacity: 0.3, marginBottom: '1rem' }} />
              <h3 style={{ color: '#fff', marginBottom: '0.5rem' }}>Ningún Vehículo Seleccionado</h3>
              <p style={{ fontSize: '0.9rem' }}>Seleccione una camioneta de la lista o registre una nueva para comenzar.</p>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};

import React, { useState, useEffect } from 'react';
import {
  History,
  RefreshCw,
  ShieldCheck,
  Users,
  Plus,
  Wrench,
  GitBranch,
  Trash2,
  Search,
  LockOpen,
  UserX,
  UserCheck,
  KeyRound,
  Layers,
  Check,
  DatabaseBackup,
  RotateCcw,
  Pencil,
} from 'lucide-react';
import { llamarApi } from '../../servicios/clienteApi';
import {
  BackupInfoDto,
  GrupoPermisosDto,
  PermisoSistemaDto,
  RegistroAuditoriaDto,
  UsuarioSeguridadDto,
} from '../../tipos/modelos';
import { usarVehiculo } from '../../contextos/ContextoVehiculo';

interface PropiedadesSolapaAdministracion {
  mostrarNotificacion: (mensaje: string, tipo?: 'error' | 'success' | 'info') => void;
}

export const SolapaAdministracion: React.FC<PropiedadesSolapaAdministracion> = ({ mostrarNotificacion }) => {
  const { catalogoAccesorios, reglasCompatibilidad, actualizarCatalogoYReglas, actualizarListaVehiculos } = usarVehiculo();

  const [registrosAuditoria, setRegistrosAuditoria] = useState<RegistroAuditoriaDto[]>([]);
  const [usuariosSistema, setUsuariosSistema] = useState<UsuarioSeguridadDto[]>([]);
  const [gruposPermisos, setGruposPermisos] = useState<GrupoPermisosDto[]>([]);
  const [catalogoPermisos, setCatalogoPermisos] = useState<PermisoSistemaDto[]>([]);
  const [backupsDisponibles, setBackupsDisponibles] = useState<BackupInfoDto[]>([]);
  const [cargandoDatos, setCargandoDatos] = useState<boolean>(false);
  const [filtroAuditoria, setFiltroAuditoria] = useState<string>('');

  // Resguardo y Restauración (T07)
  const [nombreBackup, setNombreBackup] = useState<string>('');
  const [backupSeleccionado, setBackupSeleccionado] = useState<string>('');
  const [procesandoBackup, setProcesandoBackup] = useState<boolean>(false);

  // Editar nombre/email de usuario desde Admin
  const [usuarioEditandoId, setUsuarioEditandoId] = useState<number | null>(null);
  const [editNombreUsuario, setEditNombreUsuario] = useState<string>('');
  const [editEmailUsuario, setEditEmailUsuario] = useState<string>('');

  // Resetear contraseña desde Admin (T02)
  const [usuarioResetId, setUsuarioResetId] = useState<number | null>(null);
  const [nuevaClaveReset, setNuevaClaveReset] = useState<string>('');

  // Editor de permisos Composite (T03)
  const [grupoSeleccionadoId, setGrupoSeleccionadoId] = useState<number | null>(null);
  const [permisosEditables, setPermisosEditables] = useState<string[]>([]);
  const [guardandoPermisos, setGuardandoPermisos] = useState<boolean>(false);

  // Alta / Baja de Grupos Composite personalizados (T03)
  const [nuevoGrupoCodigo, setNuevoGrupoCodigo] = useState<string>('');
  const [nuevoGrupoNombre, setNuevoGrupoNombre] = useState<string>('');
  const [nuevoGrupoSubgrupo, setNuevoGrupoSubgrupo] = useState<string>('ROL_USUARIO');
  const [creandoGrupo, setCreandoGrupo] = useState<boolean>(false);

  // Formulario nuevo accesorio (CU08)
  const [accNombre, setAccNombre] = useState<string>('');
  const [accCategoria, setAccCategoria] = useState<string>('Suspensión');
  const [accDescripcion, setAccDescripcion] = useState<string>('');
  const [creandoAccesorio, setCreandoAccesorio] = useState<boolean>(false);

  // Formulario nueva regla mecánica (CU08) — Enum TipoRegla: 1 = Requisito, 2 = Incompatibilidad
  const [reglaOrigenId, setReglaOrigenId] = useState<string>('');
  const [reglaDestinoId, setReglaDestinoId] = useState<string>('');
  const [reglaTipo, setReglaTipo] = useState<string>('1');
  const [creandoRegla, setCreandoRegla] = useState<boolean>(false);

  const cargarPanelSeguridadYAuditoria = async () => {
    setCargandoDatos(true);
    try {
      const [logs, usuarios, grupos, permisos, backups] = await Promise.all([
        llamarApi<RegistroAuditoriaDto[]>('/audit').catch(() => []),
        llamarApi<UsuarioSeguridadDto[]>('/seguridad/usuarios').catch(() => []),
        llamarApi<GrupoPermisosDto[]>('/seguridad/grupos').catch(() => []),
        llamarApi<PermisoSistemaDto[]>('/seguridad/permisos').catch(() => []),
        llamarApi<BackupInfoDto[]>('/seguridad/backups').catch(() => []),
      ]);
      setRegistrosAuditoria(Array.isArray(logs) ? logs : []);
      setUsuariosSistema(Array.isArray(usuarios) ? usuarios : []);
      setGruposPermisos(Array.isArray(grupos) ? grupos : []);
      setCatalogoPermisos(Array.isArray(permisos) ? permisos : []);
      const listaBackups = Array.isArray(backups) ? backups : [];
      setBackupsDisponibles(listaBackups);
      if (listaBackups.length > 0 && !listaBackups.some((b) => b.Archivo === backupSeleccionado)) {
        setBackupSeleccionado(listaBackups[0].Archivo);
      }
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error cargando panel de seguridad', 'error');
    } finally {
      setCargandoDatos(false);
    }
  };

  useEffect(() => {
    cargarPanelSeguridadYAuditoria();
  }, []);

  const alternarEstadoUsuario = async (usuario: UsuarioSeguridadDto) => {
    try {
      const resp = await llamarApi<{ Message: string }>(`/seguridad/usuarios/${usuario.Id}/estado`, 'PUT', {
        activo: !usuario.Activo,
      });
      mostrarNotificacion(resp.Message, 'success');
      await cargarPanelSeguridadYAuditoria();
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error cambiando estado del usuario', 'error');
    }
  };

  const desbloquearCuentaUsuario = async (usuarioId: number) => {
    try {
      const resp = await llamarApi<{ Message: string }>(`/seguridad/usuarios/${usuarioId}/desbloquear`, 'POST');
      mostrarNotificacion(resp.Message, 'success');
      await cargarPanelSeguridadYAuditoria();
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al desbloquear usuario', 'error');
    }
  };

  const cambiarRolUsuario = async (usuarioId: number, codigoGrupo: string) => {
    try {
      const resp = await llamarApi<{ Message: string }>(`/seguridad/usuarios/${usuarioId}/grupo`, 'PUT', {
        codigoGrupo,
      });
      mostrarNotificacion(resp.Message, 'success');
      await cargarPanelSeguridadYAuditoria();
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al cambiar rol del usuario', 'error');
    }
  };

  const confirmarResetContrasena = async (usuarioId: number) => {
    if (!nuevaClaveReset.trim()) return;
    try {
      const resp = await llamarApi<{ Message: string }>(`/seguridad/usuarios/${usuarioId}/resetear-contrasena`, 'POST', {
        nuevaContrasena: nuevaClaveReset,
      });
      mostrarNotificacion(resp.Message, 'success');
      setUsuarioResetId(null);
      setNuevaClaveReset('');
      await cargarPanelSeguridadYAuditoria();
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al resetear contraseña', 'error');
    }
  };

  const abrirEdicionUsuario = (u: UsuarioSeguridadDto) => {
    if (usuarioEditandoId === u.Id) {
      setUsuarioEditandoId(null);
      return;
    }
    setUsuarioEditandoId(u.Id);
    setEditNombreUsuario(u.Username);
    setEditEmailUsuario(u.Email);
  };

  const guardarEdicionUsuario = async (usuarioId: number) => {
    if (!editNombreUsuario.trim() || !editEmailUsuario.trim()) return;
    try {
      const resp = await llamarApi<{ Message: string }>(`/seguridad/usuarios/${usuarioId}`, 'PUT', {
        nombreUsuario: editNombreUsuario.trim(),
        email: editEmailUsuario.trim(),
      });
      mostrarNotificacion(resp.Message, 'success');
      setUsuarioEditandoId(null);
      await cargarPanelSeguridadYAuditoria();
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al editar usuario', 'error');
    }
  };

  const generarNuevoBackup = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!nombreBackup.trim()) return;
    setProcesandoBackup(true);
    try {
      const creado = await llamarApi<BackupInfoDto>('/seguridad/backups', 'POST', {
        nombre: nombreBackup.trim(),
      });
      setNombreBackup('');
      setBackupSeleccionado(creado.Archivo);
      await cargarPanelSeguridadYAuditoria();
      mostrarNotificacion(`Backup "${creado.Nombre}" generado correctamente.`, 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al generar backup', 'error');
    } finally {
      setProcesandoBackup(false);
    }
  };

  const restaurarDesdeBackup = async () => {
    if (!backupSeleccionado) {
      mostrarNotificacion('Seleccione un backup de la lista para restaurar.', 'error');
      return;
    }
    setProcesandoBackup(true);
    try {
      const resp = await llamarApi<{ Message: string }>('/seguridad/backups/restaurar', 'POST', {
        archivo: backupSeleccionado,
      });
      await Promise.all([
        cargarPanelSeguridadYAuditoria(),
        actualizarListaVehiculos(),
        actualizarCatalogoYReglas(),
      ]);
      mostrarNotificacion(resp.Message, 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al restaurar el sistema', 'error');
    } finally {
      setProcesandoBackup(false);
    }
  };

  const abrirEditorGrupoComposite = (grupo: GrupoPermisosDto) => {
    if (grupoSeleccionadoId === grupo.Id) {
      setGrupoSeleccionadoId(null);
      return;
    }
    setGrupoSeleccionadoId(grupo.Id);
    setPermisosEditables([...grupo.PermisosDirectos]);
  };

  const alternarPermisoEnGrupo = (codigo: string) => {
    setPermisosEditables((prev) =>
      prev.includes(codigo) ? prev.filter((p) => p !== codigo) : [...prev, codigo]
    );
  };

  const guardarPermisosDeGrupo = async (grupoId: number) => {
    setGuardandoPermisos(true);
    try {
      const resp = await llamarApi<{ Message: string }>(`/seguridad/grupos/${grupoId}/permisos`, 'PUT', {
        codigosPermisos: permisosEditables,
      });
      mostrarNotificacion(resp.Message, 'success');
      setGrupoSeleccionadoId(null);
      await cargarPanelSeguridadYAuditoria();
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al guardar permisos del grupo', 'error');
    } finally {
      setGuardandoPermisos(false);
    }
  };

  const crearNuevoGrupoComposite = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!nuevoGrupoCodigo.trim() || !nuevoGrupoNombre.trim()) return;
    setCreandoGrupo(true);
    try {
      await llamarApi('/seguridad/grupos', 'POST', {
        codigo: nuevoGrupoCodigo.trim().toUpperCase(),
        nombre: nuevoGrupoNombre.trim(),
        descripcion: `Grupo personalizado ${nuevoGrupoNombre.trim()}`,
        codigoSubgrupoHeredado: nuevoGrupoSubgrupo || null,
        codigosPermisos: [],
      });
      setNuevoGrupoCodigo('');
      setNuevoGrupoNombre('');
      await cargarPanelSeguridadYAuditoria();
      mostrarNotificacion('Nuevo grupo Composite creado con éxito.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al crear grupo de permisos', 'error');
    } finally {
      setCreandoGrupo(false);
    }
  };

  const eliminarGrupoComposite = async (grupoId: number) => {
    try {
      const resp = await llamarApi<{ Message: string }>(`/seguridad/grupos/${grupoId}`, 'DELETE');
      mostrarNotificacion(resp.Message, 'info');
      await cargarPanelSeguridadYAuditoria();
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al eliminar grupo', 'error');
    }
  };

  const crearNuevoAccesorio = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!accNombre.trim()) return;
    setCreandoAccesorio(true);
    try {
      await llamarApi('/accesorios', 'POST', {
        nombre: accNombre.trim(),
        categoria: accCategoria,
        descripcion: accDescripcion.trim() || 'Componente técnico off-road homologado',
        precio: 0,
      });
      setAccNombre('');
      setAccDescripcion('');
      await Promise.all([actualizarCatalogoYReglas(), cargarPanelSeguridadYAuditoria()]);
      mostrarNotificacion('Nuevo accesorio indexado en el catálogo.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al crear accesorio', 'error');
    } finally {
      setCreandoAccesorio(false);
    }
  };

  const crearNuevaReglaMecanica = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!reglaOrigenId || !reglaDestinoId) return;
    if (reglaOrigenId === reglaDestinoId) {
      mostrarNotificacion('Seleccione dos componentes distintos para la regla.', 'error');
      return;
    }

    setCreandoRegla(true);
    try {
      await llamarApi('/accesorios/rules', 'POST', {
        componenteOrigenId: parseInt(reglaOrigenId),
        componenteDestinoId: parseInt(reglaDestinoId),
        tipo: parseInt(reglaTipo),
      });
      setReglaOrigenId('');
      setReglaDestinoId('');
      await Promise.all([actualizarCatalogoYReglas(), cargarPanelSeguridadYAuditoria()]);
      mostrarNotificacion('Regla mecánica agregada al motor de compatibilidad.', 'success');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al crear regla', 'error');
    } finally {
      setCreandoRegla(false);
    }
  };

  const eliminarReglaMecanica = async (reglaId: number) => {
    try {
      await llamarApi(`/accesorios/rules/${reglaId}`, 'DELETE');
      await Promise.all([actualizarCatalogoYReglas(), cargarPanelSeguridadYAuditoria()]);
      mostrarNotificacion('Regla eliminada.', 'info');
    } catch (err: any) {
      mostrarNotificacion(err.message || 'Error al eliminar regla', 'error');
    }
  };

  const logsFiltrados = registrosAuditoria.filter((l) => {
    if (!filtroAuditoria.trim()) return true;
    const q = filtroAuditoria.toLowerCase();
    return (
      l.EntityName.toLowerCase().includes(q) ||
      l.Action.toLowerCase().includes(q) ||
      l.Username.toLowerCase().includes(q) ||
      (l.NewValues && l.NewValues.toLowerCase().includes(q))
    );
  });

  return (
    <div className="layout-grid-admin">
      {/* Columna 1: Gestión de Usuarios (T02), Permisos Composite (T03) y Catálogo CU08 */}
      <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
        {/* 1. Matriz de Usuarios y Control de Seguridad (T02) */}
        <div className="glass-panel" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="panel-header" style={{ marginBottom: 0 }}>
            <div className="panel-title">
              <Users size={20} color="var(--accent-color)" />
              <span>Seguridad (T02) — Usuarios, Bloqueos y Claves</span>
            </div>
            <span style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>
              {usuariosSistema.length} cuenta(s) • PBKDF2-SHA256
            </span>
          </div>

          <div style={{ overflowX: 'auto' }}>
            <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: '0.82rem', textAlign: 'left' }}>
              <thead>
                <tr style={{ borderBottom: '1px solid var(--card-border)', color: 'var(--text-secondary)' }}>
                  <th style={{ padding: '0.65rem' }}>Usuario / Email</th>
                  <th style={{ padding: '0.65rem' }}>Rol (Composite)</th>
                  <th style={{ padding: '0.65rem' }}>Estado / Fallos</th>
                  <th style={{ padding: '0.65rem' }}>Acciones de Seguridad</th>
                </tr>
              </thead>
              <tbody>
                {usuariosSistema.map((u) => {
                  const colorEstado =
                    u.Status === 'ACTIVO'
                      ? 'var(--success-color)'
                      : u.Status === 'BLOQUEADO'
                      ? 'var(--warning-color)'
                      : 'var(--danger-color)';
                  return (
                    <React.Fragment key={u.Id}>
                      <tr style={{ borderBottom: '1px solid rgba(255,255,255,0.04)' }}>
                        <td style={{ padding: '0.75rem 0.65rem' }}>
                          <div style={{ fontWeight: 600, color: '#fff' }}>{u.Username}</div>
                          <div style={{ fontSize: '0.72rem', color: 'var(--text-secondary)' }}>
                            {u.Email} • {u.ActionsCount} eventos
                          </div>
                        </td>
                        <td style={{ padding: '0.75rem 0.65rem' }}>
                          <select
                            className="form-select"
                            value={gruposPermisos.find((g) => g.Nombre === u.Role || u.Grupos.includes(g.Nombre))?.Codigo || 'ROL_USUARIO'}
                            onChange={(e) => cambiarRolUsuario(u.Id, e.target.value)}
                            style={{ padding: '0.3rem 0.5rem', fontSize: '0.76rem', minWidth: '135px' }}
                          >
                            {gruposPermisos.map((g) => (
                              <option key={g.Codigo} value={g.Codigo}>
                                {g.Nombre} ({g.PermisosEfectivos.length} perm.)
                              </option>
                            ))}
                          </select>
                        </td>
                        <td style={{ padding: '0.75rem 0.65rem' }}>
                          <span style={{ color: colorEstado, fontWeight: 700, fontSize: '0.74rem' }}>{u.Status}</span>
                          <div style={{ fontSize: '0.7rem', color: 'var(--text-secondary)' }}>
                            Fallos: {u.IntentosFallidos}/5
                          </div>
                        </td>
                        <td style={{ padding: '0.75rem 0.65rem' }}>
                          <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                            {u.EstaBloqueado && (
                              <button
                                className="btn-secondary"
                                onClick={() => desbloquearCuentaUsuario(u.Id)}
                                style={{ padding: '0.3rem 0.5rem', fontSize: '0.72rem', color: 'var(--warning-color)' }}
                                title="Desbloquear cuenta bloqueada por fuerza bruta"
                              >
                                <LockOpen size={13} />
                                <span>Desbloquear</span>
                              </button>
                            )}
                            <button
                              className="btn-secondary"
                              onClick={() => abrirEdicionUsuario(u)}
                              style={{ padding: '0.3rem 0.5rem', fontSize: '0.72rem' }}
                              title="Editar nombre de usuario y email"
                            >
                              <Pencil size={13} />
                              <span>Editar</span>
                            </button>
                            <button
                              className="btn-secondary"
                              onClick={() => setUsuarioResetId(usuarioResetId === u.Id ? null : u.Id)}
                              style={{ padding: '0.3rem 0.5rem', fontSize: '0.72rem' }}
                              title="Resetear contraseña del usuario"
                            >
                              <KeyRound size={13} />
                              <span>Reset Clave</span>
                            </button>
                            <button
                              className="btn-secondary"
                              onClick={() => alternarEstadoUsuario(u)}
                              style={{
                                padding: '0.3rem 0.5rem',
                                fontSize: '0.72rem',
                                color: u.Activo ? 'var(--danger-color)' : 'var(--success-color)',
                              }}
                              title={u.Activo ? 'Desactivar cuenta' : 'Reactivar cuenta'}
                            >
                              {u.Activo ? <UserX size={13} /> : <UserCheck size={13} />}
                              <span>{u.Activo ? 'Desactivar' : 'Activar'}</span>
                            </button>
                          </div>
                        </td>
                      </tr>
                      {usuarioEditandoId === u.Id && (
                        <tr>
                          <td colSpan={4} style={{ padding: '0.65rem', background: 'rgba(59, 130, 246, 0.08)' }}>
                            <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
                              <input
                                type="text"
                                className="form-input"
                                placeholder="Nombre de usuario"
                                value={editNombreUsuario}
                                onChange={(e) => setEditNombreUsuario(e.target.value)}
                                style={{ flex: 1, minWidth: '140px', fontSize: '0.78rem', padding: '0.4rem 0.6rem' }}
                              />
                              <input
                                type="email"
                                className="form-input"
                                placeholder="Email"
                                value={editEmailUsuario}
                                onChange={(e) => setEditEmailUsuario(e.target.value)}
                                style={{ flex: 1, minWidth: '170px', fontSize: '0.78rem', padding: '0.4rem 0.6rem' }}
                              />
                              <button
                                className="btn-primary"
                                onClick={() => guardarEdicionUsuario(u.Id)}
                                style={{ padding: '0.4rem 0.75rem', fontSize: '0.75rem' }}
                              >
                                <Check size={14} />
                                <span>Guardar</span>
                              </button>
                            </div>
                          </td>
                        </tr>
                      )}
                      {usuarioResetId === u.Id && (
                        <tr>
                          <td colSpan={4} style={{ padding: '0.65rem', background: 'rgba(249, 115, 22, 0.06)' }}>
                            <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
                              <input
                                type="password"
                                className="form-input"
                                placeholder="Nueva contraseña fuerte (ej: Temporal2026!)"
                                value={nuevaClaveReset}
                                onChange={(e) => setNuevaClaveReset(e.target.value)}
                                style={{ flex: 1, fontSize: '0.78rem', padding: '0.4rem 0.6rem' }}
                              />
                              <button
                                className="btn-primary"
                                onClick={() => confirmarResetContrasena(u.Id)}
                                style={{ padding: '0.4rem 0.75rem', fontSize: '0.75rem' }}
                              >
                                <Check size={14} />
                                <span>Aplicar Reset</span>
                              </button>
                            </div>
                          </td>
                        </tr>
                      )}
                    </React.Fragment>
                  );
                })}
              </tbody>
            </table>
          </div>
        </div>

        {/* 1B. Resguardo y Restauración del Sistema (T07) */}
        <div className="glass-panel" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="panel-header" style={{ marginBottom: 0 }}>
            <div className="panel-title">
              <DatabaseBackup size={18} color="var(--accent-color)" />
              <span>Resguardo y Restauración del Sistema (T07)</span>
            </div>
            <span style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>
              {backupsDisponibles.length} copia(s) disponible(s)
            </span>
          </div>

          <form
            onSubmit={generarNuevoBackup}
            style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap', alignItems: 'center' }}
          >
            <input
              type="text"
              className="form-input"
              placeholder="Nombre del backup (ej: Antes de defensa)"
              value={nombreBackup}
              onChange={(e) => setNombreBackup(e.target.value)}
              required
              style={{ flex: 1, minWidth: '210px', fontSize: '0.8rem', padding: '0.48rem 0.7rem' }}
            />
            <button type="submit" className="btn-primary" disabled={procesandoBackup} style={{ fontSize: '0.8rem', padding: '0.48rem 0.9rem' }}>
              <DatabaseBackup size={15} />
              <span>{procesandoBackup ? 'Procesando...' : 'Generar Backup'}</span>
            </button>
          </form>

          <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap', alignItems: 'center' }}>
            <select
              className="form-select"
              value={backupSeleccionado}
              onChange={(e) => setBackupSeleccionado(e.target.value)}
              disabled={backupsDisponibles.length === 0 || procesandoBackup}
              style={{ flex: 1, minWidth: '220px', fontSize: '0.8rem', padding: '0.48rem 0.7rem' }}
            >
              {backupsDisponibles.length === 0 ? (
                <option value="">-- No hay backups guardados --</option>
              ) : (
                backupsDisponibles.map((b) => (
                  <option key={b.Archivo} value={b.Archivo}>
                    {b.Nombre} — {new Date(b.FechaCreacionUtc).toLocaleString('es-AR')}
                  </option>
                ))
              )}
            </select>
            <button
              type="button"
              className="btn-secondary"
              disabled={!backupSeleccionado || procesandoBackup}
              onClick={restaurarDesdeBackup}
              style={{ fontSize: '0.8rem', padding: '0.48rem 0.9rem', color: 'var(--warning-color)' }}
            >
              <RotateCcw size={15} />
              <span>Restaurar desde Backup</span>
            </button>
          </div>
        </div>

        {/* 2. Árbol de Grupos y Permisos (Patrón Composite - T03) */}
        <div className="glass-panel" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="panel-header" style={{ marginBottom: 0 }}>
            <div className="panel-title">
              <Layers size={18} color="var(--accent-color)" />
              <span>Seguridad (T03) — Grupos y Permisos (Patrón Composite)</span>
            </div>
            <span style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>
              {gruposPermisos.length} grupos • {catalogoPermisos.length} permisos atómicos
            </span>
          </div>

          <form
            onSubmit={crearNuevoGrupoComposite}
            style={{
              display: 'grid',
              gridTemplateColumns: 'repeat(auto-fit, minmax(150px, 1fr))',
              gap: '0.5rem',
              padding: '0.75rem',
              borderRadius: '8px',
              background: 'rgba(255,255,255,0.02)',
              border: '1px solid var(--card-border)',
            }}
          >
            <input
              className="form-input"
              placeholder="Código (ej: ROL_MECANICO)"
              value={nuevoGrupoCodigo}
              onChange={(e) => setNuevoGrupoCodigo(e.target.value)}
              style={{ fontSize: '0.76rem', padding: '0.45rem 0.6rem' }}
              required
            />
            <input
              className="form-input"
              placeholder="Nombre (ej: Mecánico)"
              value={nuevoGrupoNombre}
              onChange={(e) => setNuevoGrupoNombre(e.target.value)}
              style={{ fontSize: '0.76rem', padding: '0.45rem 0.6rem' }}
              required
            />
            <select
              className="form-select"
              value={nuevoGrupoSubgrupo}
              onChange={(e) => setNuevoGrupoSubgrupo(e.target.value)}
              style={{ fontSize: '0.76rem', padding: '0.45rem 0.6rem' }}
            >
              <option value="">Sin subgrupo heredado</option>
              {gruposPermisos.map((g) => (
                <option key={g.Id} value={g.Codigo}>
                  Hereda: {g.Nombre}
                </option>
              ))}
            </select>
            <button type="submit" className="btn-primary" disabled={creandoGrupo} style={{ fontSize: '0.76rem', padding: '0.45rem 0.75rem' }}>
              <Plus size={14} />
              <span>{creandoGrupo ? 'Creando...' : 'Agregar Grupo'}</span>
            </button>
          </form>

          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.85rem' }}>
            {gruposPermisos.map((g) => {
              const editandoEste = grupoSeleccionadoId === g.Id;
              return (
                <div
                  key={g.Id}
                  style={{
                    background: 'rgba(255, 255, 255, 0.02)',
                    border: '1px solid var(--card-border)',
                    borderRadius: '10px',
                    padding: '0.9rem 1rem',
                  }}
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap' }}>
                    <div>
                      <strong style={{ color: '#fff', fontSize: '0.92rem' }}>{g.Nombre}</strong>{' '}
                      <span style={{ fontSize: '0.72rem', color: 'var(--accent-color)', fontFamily: 'monospace' }}>
                        [{g.Codigo}]
                      </span>
                      <div style={{ fontSize: '0.76rem', color: 'var(--text-secondary)', marginTop: '0.2rem' }}>
                        {g.Descripcion}
                      </div>
                      {g.SubgruposHeredados.length > 0 && (
                        <div style={{ fontSize: '0.74rem', color: 'var(--success-color)', marginTop: '0.25rem' }}>
                          ↳ Hereda subgrupo Composite: <strong>{g.SubgruposHeredados.join(', ')}</strong>
                        </div>
                      )}
                    </div>
                    <div style={{ display: 'flex', gap: '0.4rem' }}>
                      <button
                        type="button"
                        className="btn-secondary"
                        onClick={() => abrirEditorGrupoComposite(g)}
                        style={{ fontSize: '0.74rem', padding: '0.35rem 0.7rem' }}
                      >
                        <ShieldCheck size={14} />
                        <span>{editandoEste ? 'Cerrar Editor' : 'Editar Permisos'}</span>
                      </button>
                      {!g.EsRolSistema && (
                        <button
                          type="button"
                          className="btn-secondary"
                          onClick={() => eliminarGrupoComposite(g.Id)}
                          style={{ fontSize: '0.74rem', padding: '0.35rem 0.65rem', color: 'var(--danger-color)' }}
                          title="Eliminar grupo personalizado"
                        >
                          <Trash2 size={14} />
                        </button>
                      )}
                    </div>
                  </div>

                  <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.35rem', marginTop: '0.65rem' }}>
                    {g.PermisosEfectivos.map((cod) => {
                      const esDirecto = g.PermisosDirectos.includes(cod);
                      return (
                        <span
                          key={cod}
                          style={{
                            fontSize: '0.68rem',
                            fontFamily: 'monospace',
                            padding: '0.15rem 0.45rem',
                            borderRadius: '4px',
                            background: esDirecto ? 'rgba(249, 115, 22, 0.14)' : 'rgba(59, 130, 246, 0.14)',
                            color: esDirecto ? 'var(--accent-color)' : '#60a5fa',
                          }}
                          title={esDirecto ? 'Permiso directo del grupo' : 'Permiso heredado de subgrupo Composite'}
                        >
                          {cod} {!esDirecto && '(heredado)'}
                        </span>
                      );
                    })}
                  </div>

                  {editandoEste && (
                    <div style={{ marginTop: '0.9rem', paddingTop: '0.85rem', borderTop: '1px solid var(--card-border)' }}>
                      <div style={{ fontSize: '0.76rem', color: 'var(--text-secondary)', marginBottom: '0.5rem' }}>
                        Seleccione los permisos directos asignados a <strong>{g.Nombre}</strong>:
                      </div>
                      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(220px, 1fr))', gap: '0.45rem', marginBottom: '0.8rem' }}>
                        {catalogoPermisos.map((p) => (
                          <label
                            key={p.Codigo}
                            style={{ display: 'flex', alignItems: 'center', gap: '0.45rem', fontSize: '0.75rem', color: '#e5e7eb', cursor: 'pointer' }}
                          >
                            <input
                              type="checkbox"
                              checked={permisosEditables.includes(p.Codigo)}
                              onChange={() => alternarPermisoEnGrupo(p.Codigo)}
                              style={{ accentColor: 'var(--accent-color)' }}
                            />
                            <span>{p.Codigo}</span>
                          </label>
                        ))}
                      </div>
                      <button
                        type="button"
                        className="btn-primary"
                        disabled={guardandoPermisos}
                        onClick={() => guardarPermisosDeGrupo(g.Id)}
                        style={{ padding: '0.45rem 0.9rem', fontSize: '0.78rem' }}
                      >
                        <Check size={14} />
                        <span>{guardandoPermisos ? 'Guardando...' : 'Guardar Permisos del Grupo'}</span>
                      </button>
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </div>

        {/* 3. CU08: Catálogo y Reglas Mecánicas */}
        <div className="glass-panel" style={{ display: 'flex', flexDirection: 'column', gap: '1.25rem' }}>
          <div className="panel-header" style={{ marginBottom: 0 }}>
            <div className="panel-title">
              <Wrench size={18} color="var(--accent-color)" />
              <span>CU08 — Catálogo y Reglas Mecánicas (Strategy)</span>
            </div>
            <span style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>
              {catalogoAccesorios.length} partes • {reglasCompatibilidad.length} reglas
            </span>
          </div>

          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(250px, 1fr))', gap: '1rem' }}>
            <form
              onSubmit={crearNuevoAccesorio}
              style={{ background: 'rgba(255,255,255,0.02)', border: '1px solid var(--card-border)', borderRadius: '12px', padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.7rem' }}
            >
              <div style={{ fontSize: '0.85rem', fontWeight: 600, color: '#fff' }}>Nuevo Accesorio</div>
              <input type="text" className="form-input" required placeholder="Ej: Bloqueo Diferencial ARB" value={accNombre} onChange={(e) => setAccNombre(e.target.value)} />
              <select className="form-select" value={accCategoria} onChange={(e) => setAccCategoria(e.target.value)}>
                <option value="Suspensión">Suspensión</option>
                <option value="Neumático">Neumático</option>
                <option value="Paragolpes">Paragolpes / Bumper</option>
                <option value="Rescate">Rescate / Winch</option>
                <option value="Transmisión">Transmisión / Bloqueos</option>
              </select>
              <input type="text" className="form-input" placeholder="Descripción técnica..." value={accDescripcion} onChange={(e) => setAccDescripcion(e.target.value)} />
              <button type="submit" className="btn-primary" disabled={creandoAccesorio}>
                <Plus size={15} />
                <span>{creandoAccesorio ? 'Indexando...' : 'Indexar en Catálogo'}</span>
              </button>
            </form>

            <form
              onSubmit={crearNuevaReglaMecanica}
              style={{ background: 'rgba(255,255,255,0.02)', border: '1px solid var(--card-border)', borderRadius: '12px', padding: '1rem', display: 'flex', flexDirection: 'column', gap: '0.7rem' }}
            >
              <div style={{ fontSize: '0.85rem', fontWeight: 600, color: '#fff' }}>Nueva Regla Mecánica</div>
              <select className="form-select" required value={reglaOrigenId} onChange={(e) => setReglaOrigenId(e.target.value)}>
                <option value="">-- Seleccione Origen --</option>
                {catalogoAccesorios.map((a) => (
                  <option key={a.Id} value={a.Id}>[{a.Categoria}] {a.Nombre}</option>
                ))}
              </select>
              <select className="form-select" value={reglaTipo} onChange={(e) => setReglaTipo(e.target.value)}>
                <option value="1">🔗 Requisito Obligatorio</option>
                <option value="2">🚫 Incompatibilidad Física</option>
              </select>
              <select className="form-select" required value={reglaDestinoId} onChange={(e) => setReglaDestinoId(e.target.value)}>
                <option value="">-- Seleccione Destino --</option>
                {catalogoAccesorios.map((a) => (
                  <option key={a.Id} value={a.Id}>[{a.Categoria}] {a.Nombre}</option>
                ))}
              </select>
              <button type="submit" className="btn-secondary" disabled={creandoRegla}>
                <GitBranch size={15} />
                <span>{creandoRegla ? 'Guardando...' : 'Agregar Regla'}</span>
              </button>
            </form>
          </div>

          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.45rem' }}>
            {reglasCompatibilidad.map((r) => {
              const esRequisito = r.Tipo === 'Requisito' || r.Tipo === '1';
              return (
                <div
                  key={r.Id}
                  style={{
                    background: 'rgba(255, 255, 255, 0.02)',
                    border: '1px solid var(--card-border)',
                    borderRadius: '8px',
                    padding: '0.55rem 0.85rem',
                    display: 'flex',
                    justifyContent: 'space-between',
                    alignItems: 'center',
                    fontSize: '0.8rem',
                  }}
                >
                  <div>
                    <strong style={{ color: '#fff' }}>{r.ComponenteOrigenNombre}</strong>
                    <span style={{ color: esRequisito ? 'var(--warning-color)' : 'var(--danger-color)', fontWeight: 700, margin: '0 0.4rem' }}>
                      {esRequisito ? '➔ REQUIERE ➔' : '➔ INCOMPATIBLE CON ➔'}
                    </span>
                    <strong style={{ color: '#fff' }}>{r.ComponenteDestinoNombre}</strong>
                  </div>
                  <button type="button" className="btn-danger-icon" onClick={() => eliminarReglaMecanica(r.Id)} style={{ padding: '0.25rem 0.4rem' }}>
                    <Trash2 size={13} />
                  </button>
                </div>
              );
            })}
          </div>
        </div>
      </div>

      {/* Columna 2: Bitácora de Auditoría y Seguridad (T06) */}
      <div className="glass-panel" style={{ display: 'flex', flexDirection: 'column', gap: '1rem', height: 'fit-content' }}>
        <div className="panel-header" style={{ marginBottom: 0 }}>
          <div className="panel-title">
            <History size={18} color="var(--accent-color)" />
            <span>Auditoría & Seguridad (T06)</span>
          </div>
          <button
            onClick={cargarPanelSeguridadYAuditoria}
            disabled={cargandoDatos}
            style={{ background: 'transparent', border: 'none', color: 'var(--accent-color)', fontSize: '0.75rem', cursor: 'pointer', display: 'flex', alignItems: 'center', gap: '0.25rem' }}
          >
            <RefreshCw size={12} className={cargandoDatos ? 'animate-spin' : ''} />
            <span>Actualizar</span>
          </button>
        </div>

        <div style={{ position: 'relative' }}>
          <input
            type="text"
            className="form-input"
            placeholder="Filtrar (LOGIN, BLOQUEADA, Seguridad, Usuario...)"
            value={filtroAuditoria}
            onChange={(e) => setFiltroAuditoria(e.target.value)}
            style={{ paddingLeft: '2.1rem', fontSize: '0.8rem', paddingBlock: '0.45rem' }}
          />
          <Search size={14} color="var(--text-secondary)" style={{ position: 'absolute', left: '0.75rem', top: '50%', transform: 'translateY(-50%)' }} />
        </div>

        <div style={{ display: 'flex', flexDirection: 'column', gap: '0.65rem', maxHeight: '720px', overflowY: 'auto' }}>
          {logsFiltrados.length === 0 ? (
            <div style={{ textAlign: 'center', padding: '1.5rem', color: 'var(--text-secondary)', fontSize: '0.8rem' }}>
              No hay eventos de auditoría que coincidan.
            </div>
          ) : (
            logsFiltrados.map((log) => {
              const hora = new Date(log.Timestamp).toLocaleTimeString('es-AR');
              const esAlerta = log.Action.includes('FALLIDO') || log.Action.includes('BLOQUE') || log.Action.includes('DELETE') || log.Action.includes('ALERTA');
              const esExito = log.Action.includes('EXITOSO') || log.Action === 'INSERT' || log.Action.includes('REGISTRO');

              return (
                <div
                  key={log.Id}
                  style={{
                    background: 'rgba(255, 255, 255, 0.02)',
                    border: '1px solid var(--card-border)',
                    borderRadius: '8px',
                    padding: '0.75rem',
                    fontSize: '0.78rem',
                  }}
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', marginBottom: '0.3rem', gap: '0.5rem' }}>
                    <span style={{ fontWeight: 700, color: esAlerta ? 'var(--danger-color)' : esExito ? 'var(--success-color)' : 'var(--accent-color)' }}>
                      {log.EntityName} [{log.Action}]
                    </span>
                    <span style={{ color: 'var(--text-secondary)', fontSize: '0.7rem' }}>{hora}</span>
                  </div>

                  <div style={{ color: 'var(--text-secondary)', marginBottom: '0.3rem', fontSize: '0.74rem' }}>
                    Por: <strong style={{ color: '#fff' }}>{log.Username}</strong>
                    {log.IpAddress && <span> • IP: {log.IpAddress}</span>}
                  </div>

                  {(() => {
                    let camposDiff: Array<{ campo: string; antes: string; despues: string }> = [];
                    if (log.OldValues && log.NewValues) {
                      try {
                        const objAntes = JSON.parse(log.OldValues);
                        const objDespues = JSON.parse(log.NewValues);
                        if (objAntes && objDespues && typeof objAntes === 'object' && typeof objDespues === 'object') {
                          const claves = Array.from(new Set([...Object.keys(objAntes), ...Object.keys(objDespues)]));
                          camposDiff = claves
                            .filter((k) => String(objAntes[k] ?? '') !== String(objDespues[k] ?? ''))
                            .map((k) => ({
                              campo: k,
                              antes: String(objAntes[k] ?? '—'),
                              despues: String(objDespues[k] ?? '—'),
                            }));
                        }
                      } catch {
                        camposDiff = [];
                      }
                    }

                    if (camposDiff.length > 0) {
                      return (
                        <div style={{ background: 'rgba(249,115,22,0.08)', borderLeft: '2px solid var(--accent-color)', padding: '0.35rem 0.55rem', fontSize: '0.73rem', fontFamily: 'monospace', marginBottom: '0.25rem', wordBreak: 'break-word' }}>
                          {camposDiff.map((d) => (
                            <div key={d.campo} style={{ color: '#e2e8f0' }}>
                              <strong style={{ color: 'var(--accent-color)' }}>{d.campo}:</strong>{' '}
                              <span style={{ color: '#fca5a5' }}>{d.antes}</span>{' '}
                              <span style={{ color: '#94a3b8' }}>➔</span>{' '}
                              <span style={{ color: '#86efac', fontWeight: 700 }}>{d.despues}</span>
                            </div>
                          ))}
                        </div>
                      );
                    }

                    return (
                      <>
                        {log.OldValues && (
                          <div style={{ background: 'rgba(239,68,68,0.05)', borderLeft: '2px solid var(--danger-color)', padding: '0.25rem 0.5rem', fontSize: '0.69rem', fontFamily: 'monospace', color: 'var(--text-secondary)', marginBottom: '0.25rem', wordBreak: 'break-all' }}>
                            Antes: {log.OldValues}
                          </div>
                        )}
                        {log.NewValues && (
                          <div style={{ background: 'rgba(34,197,94,0.05)', borderLeft: '2px solid var(--success-color)', padding: '0.25rem 0.5rem', fontSize: '0.69rem', fontFamily: 'monospace', color: '#fff', wordBreak: 'break-all' }}>
                            Después: {log.NewValues}
                          </div>
                        )}
                      </>
                    );
                  })()}
                </div>
              );
            })
          )}
        </div>
      </div>
    </div>
  );
};

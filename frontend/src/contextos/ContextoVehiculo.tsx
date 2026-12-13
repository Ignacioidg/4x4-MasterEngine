import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import { llamarApi } from '../servicios/clienteApi';
import { Accesorio, ConfiguracionBuild, ReglaCompatibilidadDto, Vehiculo } from '../tipos/modelos';
import { usarAutenticacion } from './ContextoAutenticacion';

export type SolapaActiva = 'garaje' | 'workbench' | 'mantenimiento' | 'reportes' | 'administracion' | 'tienda';

interface ContextoVehiculoTipo {
  vehiculos: Vehiculo[];
  vehiculoActivo: Vehiculo | null;
  catalogoAccesorios: Accesorio[];
  reglasCompatibilidad: ReglaCompatibilidadDto[];
  configuracionesGuardadas: ConfiguracionBuild[];
  estaCargando: boolean;
  solapaActiva: SolapaActiva;
  cambiarSolapaActiva: (solapa: SolapaActiva) => void;
  consultaTiendaPendiente: string;
  establecerConsultaTiendaPendiente: (consulta: string) => void;
  irATiendaConBusqueda: (consulta: string) => void;
  seleccionarVehiculo: (id: number) => Promise<void>;
  actualizarListaVehiculos: (vehiculoObjetivoId?: number) => Promise<void>;
  actualizarCatalogoYReglas: () => Promise<void>;
  crearVehiculo: (datos: {
    marca: string;
    modelo: string;
    anio: number;
    patente: string;
    trimId: string;
    kilometrajeInicial: number;
  }) => Promise<Vehiculo>;
  actualizarVehiculo: (
    id: number,
    datos: {
      patente?: string;
      trimId?: string;
      kilometrajeActual?: number;
      marca?: string;
      modelo?: string;
      anio?: number;
    }
  ) => Promise<void>;
  eliminarVehiculo: (id: number) => Promise<void>;
  equiparAccesorio: (accesorioId: number) => Promise<void>;
  desequiparAccesorio: (accesorioId: number) => Promise<void>;
  guardarConfiguracion: (nombre: string) => Promise<void>;
  cargarConfiguracion: (buildId: number) => Promise<void>;
  renombrarConfiguracion: (buildId: number, nuevoNombre: string) => Promise<void>;
  eliminarConfiguracion: (buildId: number) => Promise<void>;
  obtenerTodasLasConfiguraciones: () => Promise<ConfiguracionBuild[]>;
  registrarTrayecto: (kilometros: number, suelo: number) => Promise<void>;
  eliminarTrayecto: (trayectoId: number) => Promise<void>;
  reiniciarDesgastePorService: (componenteId: number) => Promise<void>;
}

const ContextoVehiculo = createContext<ContextoVehiculoTipo | undefined>(undefined);

export const ProveedorVehiculo: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const { estaAutenticado } = usarAutenticacion();
  const [vehiculos, setVehiculos] = useState<Vehiculo[]>([]);
  const [vehiculoActivo, setVehiculoActivo] = useState<Vehiculo | null>(null);
  const [catalogoAccesorios, setCatalogoAccesorios] = useState<Accesorio[]>([]);
  const [reglasCompatibilidad, setReglasCompatibilidad] = useState<ReglaCompatibilidadDto[]>([]);
  const [configuracionesGuardadas, setConfiguracionesGuardadas] = useState<ConfiguracionBuild[]>([]);
  const [estaCargando, setEstaCargando] = useState<boolean>(false);
  const [solapaActiva, setSolapaActiva] = useState<SolapaActiva>('garaje');
  const [consultaTiendaPendiente, setConsultaTiendaPendiente] = useState<string>('');

  const actualizarCatalogoYReglas = useCallback(async () => {
    try {
      const [datosAccesorios, datosReglas] = await Promise.all([
        llamarApi<Accesorio[]>('/accesorios'),
        llamarApi<ReglaCompatibilidadDto[]>('/accesorios/rules').catch(() => [] as ReglaCompatibilidadDto[]),
      ]);
      setCatalogoAccesorios(Array.isArray(datosAccesorios) ? datosAccesorios : []);
      setReglasCompatibilidad(Array.isArray(datosReglas) ? datosReglas : []);
    } catch (err) {
      console.error('Error cargando catálogo de accesorios:', err);
    }
  }, []);

  const cargarConfiguracionesDeVehiculo = useCallback(async (vehiculoId: number) => {
    try {
      const datos = await llamarApi<ConfiguracionBuild[]>(`/vehiculos/${vehiculoId}/builds`);
      setConfiguracionesGuardadas(Array.isArray(datos) ? datos : []);
    } catch (err) {
      console.error('Error cargando configuraciones guardadas:', err);
    }
  }, []);

  const seleccionarVehiculo = useCallback(
    async (id: number) => {
      setEstaCargando(true);
      try {
        const [vehiculo] = await Promise.all([
          llamarApi<Vehiculo>(`/vehiculos/${id}`),
          cargarConfiguracionesDeVehiculo(id),
        ]);
        setVehiculoActivo(vehiculo);
      } catch (err) {
        console.error('Error seleccionando vehículo:', err);
      } finally {
        setEstaCargando(false);
      }
    },
    [cargarConfiguracionesDeVehiculo]
  );

  const actualizarListaVehiculos = useCallback(
    async (vehiculoObjetivoId?: number) => {
      if (!estaAutenticado) return;
      try {
        const datos = await llamarApi<Vehiculo[]>('/vehiculos');
        setVehiculos(datos);
        if (datos.length > 0) {
          if (vehiculoObjetivoId && datos.some((v) => v.Id === vehiculoObjetivoId)) {
            await seleccionarVehiculo(vehiculoObjetivoId);
          } else if (!vehiculoActivo || !datos.some((v) => v.Id === vehiculoActivo.Id)) {
            await seleccionarVehiculo(datos[0].Id);
          } else {
            await seleccionarVehiculo(vehiculoActivo.Id);
          }
        } else {
          setVehiculoActivo(null);
          setConfiguracionesGuardadas([]);
        }
      } catch (err) {
        console.error('Error cargando vehículos:', err);
      }
    },
    [estaAutenticado, vehiculoActivo, seleccionarVehiculo]
  );

  useEffect(() => {
    if (estaAutenticado) {
      actualizarListaVehiculos();
      actualizarCatalogoYReglas();
    } else {
      setVehiculos([]);
      setVehiculoActivo(null);
      setConfiguracionesGuardadas([]);
      setSolapaActiva('garaje');
    }
  }, [estaAutenticado]);

  const crearVehiculo = async (datos: {
    marca: string;
    modelo: string;
    anio: number;
    patente: string;
    trimId: string;
    kilometrajeInicial: number;
  }) => {
    const vehiculo = await llamarApi<Vehiculo>('/vehiculos', 'POST', datos);
    await actualizarListaVehiculos(vehiculo.Id);
    return vehiculo;
  };

  const actualizarVehiculo = async (id: number, datos: any) => {
    await llamarApi(`/vehiculos/${id}`, 'PUT', datos);
    await actualizarListaVehiculos(id);
  };

  const eliminarVehiculo = async (id: number) => {
    await llamarApi(`/vehiculos/${id}`, 'DELETE');
    await actualizarListaVehiculos();
  };

  const equiparAccesorio = async (accesorioId: number) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/vehiculos/${vehiculoActivo.Id}/accessories/${accesorioId}`, 'POST');
    await seleccionarVehiculo(vehiculoActivo.Id);
  };

  const desequiparAccesorio = async (accesorioId: number) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/vehiculos/${vehiculoActivo.Id}/accessories/${accesorioId}`, 'DELETE');
    await seleccionarVehiculo(vehiculoActivo.Id);
  };

  const guardarConfiguracion = async (nombre: string) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/vehiculos/${vehiculoActivo.Id}/builds`, 'POST', { nombre });
    await cargarConfiguracionesDeVehiculo(vehiculoActivo.Id);
  };

  const cargarConfiguracion = async (buildId: number) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/vehiculos/${vehiculoActivo.Id}/builds/${buildId}/load`, 'POST');
    await seleccionarVehiculo(vehiculoActivo.Id);
  };

  const renombrarConfiguracion = async (buildId: number, nuevoNombre: string) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/vehiculos/${vehiculoActivo.Id}/builds/${buildId}`, 'PUT', { nombre: nuevoNombre });
    await cargarConfiguracionesDeVehiculo(vehiculoActivo.Id);
  };

  const eliminarConfiguracion = async (buildId: number) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/vehiculos/${vehiculoActivo.Id}/builds/${buildId}`, 'DELETE');
    await cargarConfiguracionesDeVehiculo(vehiculoActivo.Id);
  };

  const obtenerTodasLasConfiguraciones = async (): Promise<ConfiguracionBuild[]> => {
    try {
      return await llamarApi<ConfiguracionBuild[]>('/vehiculos/builds/all');
    } catch {
      return [];
    }
  };

  const registrarTrayecto = async (kilometros: number, suelo: number) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/maintenance/vehicles/${vehiculoActivo.Id}/trayecto`, 'POST', { kilometros, suelo });
    await actualizarListaVehiculos(vehiculoActivo.Id);
  };

  const eliminarTrayecto = async (trayectoId: number) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/maintenance/vehicles/${vehiculoActivo.Id}/trayectos/${trayectoId}`, 'DELETE');
    await actualizarListaVehiculos(vehiculoActivo.Id);
  };

  const reiniciarDesgastePorService = async (componenteId: number) => {
    if (!vehiculoActivo) throw new Error('Seleccione un vehículo primero.');
    await llamarApi(`/maintenance/vehicles/${vehiculoActivo.Id}/components/${componenteId}/reset`, 'POST');
    await seleccionarVehiculo(vehiculoActivo.Id);
  };

  const irATiendaConBusqueda = (consulta: string) => {
    setConsultaTiendaPendiente(consulta);
    setSolapaActiva('tienda');
  };

  return (
    <ContextoVehiculo.Provider
      value={{
        vehiculos,
        vehiculoActivo,
        catalogoAccesorios,
        reglasCompatibilidad,
        configuracionesGuardadas,
        estaCargando,
        solapaActiva,
        cambiarSolapaActiva: setSolapaActiva,
        consultaTiendaPendiente,
        establecerConsultaTiendaPendiente: setConsultaTiendaPendiente,
        irATiendaConBusqueda,
        seleccionarVehiculo,
        actualizarListaVehiculos,
        actualizarCatalogoYReglas,
        crearVehiculo,
        actualizarVehiculo,
        eliminarVehiculo,
        equiparAccesorio,
        desequiparAccesorio,
        guardarConfiguracion,
        cargarConfiguracion,
        renombrarConfiguracion,
        eliminarConfiguracion,
        obtenerTodasLasConfiguraciones,
        registrarTrayecto,
        eliminarTrayecto,
        reiniciarDesgastePorService,
      }}
    >
      {children}
    </ContextoVehiculo.Provider>
  );
};

export const usarVehiculo = () => {
  const contexto = useContext(ContextoVehiculo);
  if (!contexto) {
    throw new Error('usarVehiculo debe utilizarse dentro de ProveedorVehiculo');
  }
  return contexto;
};

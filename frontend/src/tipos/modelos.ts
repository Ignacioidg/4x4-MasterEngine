export interface UsuarioSesion {
  Id?: number;
  Username: string;
  Email?: string;
  Role: 'Administrador' | 'Usuario' | string;
  Token?: string;
  RefreshToken?: string;
  Permisos: string[];
}

export interface RespuestaAutenticacion {
  Username: string;
  Email: string;
  Role: string;
  Token: string;
  RefreshToken: string;
  ExpiraEnUtc: string;
  Permisos: string[];
}

export interface Accesorio {
  Id: number;
  Nombre: string;
  Descripcion: string;
  Precio: number;
  Categoria: string;
}

export interface ReglaCompatibilidadDto {
  Id: number;
  ComponenteOrigenId: number;
  ComponenteOrigenNombre: string;
  ComponenteDestinoId: number;
  ComponenteDestinoNombre: string;
  Tipo: 'Requisito' | 'Incompatibilidad' | string;
}

export interface UsuarioSeguridadDto {
  Id: number;
  Username: string;
  Email: string;
  Role: string;
  Activo: boolean;
  EstaBloqueado: boolean;
  IntentosFallidos: number;
  BloqueadoHastaUtc?: string;
  FechaCreacionUtc?: string;
  UltimoAccesoUtc?: string;
  VehiclesCount: number;
  ActionsCount: number;
  Status: 'ACTIVO' | 'INACTIVO' | 'BLOQUEADO' | string;
  Grupos: string[];
  PermisosEfectivos: string[];
}

export interface PermisoSistemaDto {
  Id: number;
  Codigo: string;
  Nombre: string;
  Modulo: string;
}

export interface GrupoPermisosDto {
  Id: number;
  Codigo: string;
  Nombre: string;
  Descripcion: string;
  EsRolSistema: boolean;
  PermisosDirectos: string[];
  SubgruposHeredados: string[];
  PermisosEfectivos: string[];
}

export interface ComponenteDesgaste {
  Id: number;
  Nombre: string;
  VidaUtilKmEquivalentes: number;
  DesgasteAcumulado: number;
  KilometrosSeverosAcumulados: number;
}

export interface Trayecto {
  Id: number;
  VehiculoId?: number;
  Kilometros: number;
  Suelo?: number;
  TipoSuelo?: number;
  Fecha: string;
}

export interface ConfiguracionBuild {
  Id: number;
  Nombre: string;
  VehiculoId?: number;
  Vehiculo?: string;
  CantidadAccesorios?: number;
  Accesorios?: Accesorio[];
}

export interface PublicacionMercadoLibre {
  Id: string;
  Title: string;
  Price: number;
  CurrencyId: string;
  Thumbnail: string;
  Permalink: string;
  Condition: string;
  FreeShipping: boolean;
  SellerNickname?: string;
}

export interface ResultadoBusquedaMercadoLibre {
  Query: string;
  Total: number;
  Results: PublicacionMercadoLibre[];
  ErrorMessage?: string;
}

export interface Vehiculo {
  Id: number;
  Marca: string;
  Modelo: string;
  Anio: number;
  Patente: string;
  TrimId?: string;
  KilometrajeInicial: number;
  KilometrajeActual: number;
  AccesoriosEquipados?: Accesorio[];
  ComponentesDesgaste?: ComponenteDesgaste[];
  Trayectos?: Trayecto[];
  Builds?: ConfiguracionBuild[];
}

export interface RegistroAuditoriaDto {
  Id: number;
  EntityName: string;
  Action: string;
  Username: string;
  IpAddress?: string;
  Timestamp: string;
  PrimaryKey: string;
  OldValues?: string;
  NewValues?: string;
}

export interface MarcaVehiculo {
  MakeId: number;
  MakeName: string;
}

export interface ModeloVehiculo {
  ModelId: number;
  ModelName: string;
  MakeName: string;
}

export interface ResultadoDecodificarVin {
  Vin: string;
  Year?: number;
  Make: string;
  Model: string;
  DriveType: string;
  VehicleType: string;
  Trim: string;
}

export interface BackupInfoDto {
  Archivo: string;
  Nombre: string;
  FechaCreacionUtc: string;
  TamanoBytes: number;
}

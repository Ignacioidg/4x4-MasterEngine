import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import { llamarApi } from '../servicios/clienteApi';
import { RespuestaAutenticacion, UsuarioSesion } from '../tipos/modelos';

interface ContextoAutenticacionTipo {
  usuario: UsuarioSesion | null;
  token: string | null;
  estaAutenticado: boolean;
  iniciarSesion: (usuarioOEmail: string, contrasena: string) => Promise<void>;
  registrarUsuario: (nombreUsuario: string, email: string, contrasena: string) => Promise<void>;
  cerrarSesion: () => Promise<void>;
  cambiarContrasena: (contrasenaActual: string, contrasenaNueva: string) => Promise<void>;
  tienePermiso: (codigoPermiso: string) => boolean;
}

const ContextoAutenticacion = createContext<ContextoAutenticacionTipo | undefined>(undefined);

function leerPermisosGuardados(): string[] {
  try {
    const raw = localStorage.getItem('4me_permisos');
    return raw ? JSON.parse(raw) : [];
  } catch {
    return [];
  }
}

export const ProveedorAutenticacion: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [token, setToken] = useState<string | null>(() => localStorage.getItem('4me_token'));
  const [usuario, setUsuario] = useState<UsuarioSesion | null>(() => {
    const username = localStorage.getItem('4me_username');
    const role = localStorage.getItem('4me_role');
    if (username && role) {
      return {
        Username: username,
        Email: localStorage.getItem('4me_email') || '',
        Role: role,
        Token: localStorage.getItem('4me_token') || undefined,
        RefreshToken: localStorage.getItem('4me_refresh_token') || undefined,
        Permisos: leerPermisosGuardados(),
      };
    }
    return null;
  });

  const guardarSesion = useCallback((datos: RespuestaAutenticacion) => {
    localStorage.setItem('4me_token', datos.Token);
    localStorage.setItem('4me_refresh_token', datos.RefreshToken || '');
    localStorage.setItem('4me_username', datos.Username);
    localStorage.setItem('4me_email', datos.Email || '');
    localStorage.setItem('4me_role', datos.Role);
    localStorage.setItem('4me_permisos', JSON.stringify(datos.Permisos || []));

    setToken(datos.Token);
    setUsuario({
      Username: datos.Username,
      Email: datos.Email,
      Role: datos.Role,
      Token: datos.Token,
      RefreshToken: datos.RefreshToken,
      Permisos: datos.Permisos || [],
    });
  }, []);

  const limpiarEstadoLocal = useCallback(() => {
    localStorage.removeItem('4me_token');
    localStorage.removeItem('4me_refresh_token');
    localStorage.removeItem('4me_username');
    localStorage.removeItem('4me_email');
    localStorage.removeItem('4me_role');
    localStorage.removeItem('4me_permisos');
    setToken(null);
    setUsuario(null);
  }, []);

  useEffect(() => {
    const alDesautorizar = () => limpiarEstadoLocal();
    const alRenovar = (ev: Event) => {
      const detalle = (ev as CustomEvent<RespuestaAutenticacion>).detail;
      if (detalle) guardarSesion(detalle);
    };

    window.addEventListener('auth:unauthorized', alDesautorizar);
    window.addEventListener('auth:refreshed', alRenovar);
    return () => {
      window.removeEventListener('auth:unauthorized', alDesautorizar);
      window.removeEventListener('auth:refreshed', alRenovar);
    };
  }, [guardarSesion, limpiarEstadoLocal]);

  const iniciarSesion = async (username: string, password: string) => {
    const datos = await llamarApi<RespuestaAutenticacion>('/auth/login', 'POST', { username, password });
    guardarSesion(datos);
  };

  const registrarUsuario = async (username: string, email: string, password: string) => {
    const datos = await llamarApi<RespuestaAutenticacion>('/auth/register', 'POST', { username, email, password });
    guardarSesion(datos);
  };

  const cerrarSesion = async () => {
    const refreshToken = localStorage.getItem('4me_refresh_token');
    try {
      if (token) {
        await llamarApi('/auth/logout', 'POST', { refreshToken });
      }
    } catch {
      // Incluso si falla la red, limpiamos la sesión local
    } finally {
      limpiarEstadoLocal();
    }
  };

  const cambiarContrasena = async (contrasenaActual: string, contrasenaNueva: string) => {
    await llamarApi('/auth/cambiar-contrasena', 'POST', { contrasenaActual, contrasenaNueva });
    limpiarEstadoLocal();
  };

  const tienePermiso = useCallback(
    (codigoPermiso: string): boolean => {
      if (!usuario) return false;
      if (usuario.Permisos && usuario.Permisos.length > 0) {
        return usuario.Permisos.some((p) => p.toUpperCase() === codigoPermiso.toUpperCase());
      }
      return usuario.Role === 'Administrador';
    },
    [usuario]
  );

  return (
    <ContextoAutenticacion.Provider
      value={{
        usuario,
        token,
        estaAutenticado: !!token && !!usuario,
        iniciarSesion,
        registrarUsuario,
        cerrarSesion,
        cambiarContrasena,
        tienePermiso,
      }}
    >
      {children}
    </ContextoAutenticacion.Provider>
  );
};

export const usarAutenticacion = () => {
  const contexto = useContext(ContextoAutenticacion);
  if (!contexto) {
    throw new Error('usarAutenticacion debe utilizarse dentro de ProveedorAutenticacion');
  }
  return contexto;
};

import { RespuestaAutenticacion } from '../tipos/modelos';

const URL_BASE_API = '/api';

let promesaRenovacionEnCurso: Promise<string | null> | null = null;

/**
 * Intenta renovar silenciosamente el Access Token JWT usando el Refresh Token almacenado.
 * Si tiene éxito, rota y guarda el nuevo par de tokens para que la sesión no se interrumpa.
 */
async function intentarRenovarSesion(): Promise<string | null> {
  if (promesaRenovacionEnCurso) return promesaRenovacionEnCurso;

  promesaRenovacionEnCurso = (async () => {
    const refreshToken = localStorage.getItem('4me_refresh_token');
    if (!refreshToken) return null;

    try {
      const respuesta = await fetch(`${URL_BASE_API}/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken }),
      });

      if (!respuesta.ok) return null;

      const datos: RespuestaAutenticacion = await respuesta.json();
      localStorage.setItem('4me_token', datos.Token);
      localStorage.setItem('4me_refresh_token', datos.RefreshToken);
      localStorage.setItem('4me_username', datos.Username);
      localStorage.setItem('4me_email', datos.Email || '');
      localStorage.setItem('4me_role', datos.Role);
      localStorage.setItem('4me_permisos', JSON.stringify(datos.Permisos || []));

      window.dispatchEvent(new CustomEvent('auth:refreshed', { detail: datos }));
      return datos.Token;
    } catch {
      return null;
    } finally {
      promesaRenovacionEnCurso = null;
    }
  })();

  return promesaRenovacionEnCurso;
}

function limpiarSesionLocal() {
  localStorage.removeItem('4me_token');
  localStorage.removeItem('4me_refresh_token');
  localStorage.removeItem('4me_username');
  localStorage.removeItem('4me_email');
  localStorage.removeItem('4me_role');
  localStorage.removeItem('4me_permisos');
}

/**
 * Cliente HTTP centralizado de 4x4 MasterEngine.
 * Adjunta automáticamente el token JWT Bearer y maneja renovación transparente con Refresh Token ante HTTP 401.
 */
export async function llamarApi<T>(
  ruta: string,
  metodo: 'GET' | 'POST' | 'PUT' | 'DELETE' = 'GET',
  cuerpo: unknown = null,
  tokenExplicito: string | null = null,
  yaReintento = false
): Promise<T> {
  const cabeceras: Record<string, string> = {
    'Content-Type': 'application/json',
  };

  const tokenActivo = tokenExplicito || localStorage.getItem('4me_token');
  if (tokenActivo) {
    cabeceras['Authorization'] = `Bearer ${tokenActivo}`;
  }

  const opciones: RequestInit = {
    method: metodo,
    headers: cabeceras,
  };

  if (cuerpo !== null && cuerpo !== undefined) {
    opciones.body = JSON.stringify(cuerpo);
  }

  const url = ruta.startsWith('http')
    ? ruta
    : `${URL_BASE_API}${ruta.startsWith('/') ? ruta : `/${ruta}`}`;

  try {
    const respuesta = await fetch(url, opciones);

    // Si vence el Access Token (401), intentar rotación automática con Refresh Token una sola vez
    const esRutaAuth = ruta.includes('/auth/') || ruta.includes('/autenticacion/');
    if (respuesta.status === 401 && !esRutaAuth && !yaReintento) {
      const nuevoToken = await intentarRenovarSesion();
      if (nuevoToken) {
        return llamarApi<T>(ruta, metodo, cuerpo, nuevoToken, true);
      }
    }

    const texto = await respuesta.text();
    let datos: any = {};
    if (texto) {
      if (texto.trim().startsWith('<!doctype') || texto.trim().startsWith('<html')) {
        throw new Error('El endpoint solicitado no está activo en la API. Reinicie el backend en Visual Studio.');
      }
      try {
        datos = JSON.parse(texto);
      } catch {
        datos = { message: texto };
      }
    }

    if (respuesta.status === 401) {
      if (!esRutaAuth && !ruta.includes('/catalog/')) {
        limpiarSesionLocal();
        window.dispatchEvent(new Event('auth:unauthorized'));
      }
      throw new Error(datos.Message || datos.message || 'Sesión expirada o no autorizada. Inicie sesión nuevamente.');
    }

    if (!respuesta.ok) {
      throw new Error(datos.Message || datos.message || `Error del servidor (${respuesta.status})`);
    }

    return datos as T;
  } catch (err: any) {
    console.error(`[Error API] ${metodo} ${url}:`, err);
    if (err.name === 'TypeError' && err.message?.includes('fetch')) {
      throw new Error('No se pudo conectar con la API .NET. Verifique que el proyecto API esté ejecutándose.');
    }
    throw err;
  }
}

import React from 'react';
import { BarChart3, Compass, LayoutDashboard, ShieldAlert, Wrench, ShoppingBag } from 'lucide-react';
import { SolapaActiva, usarVehiculo } from '../../contextos/ContextoVehiculo';
import { usarAutenticacion } from '../../contextos/ContextoAutenticacion';

export const MenuLateral: React.FC = () => {
  const { solapaActiva, cambiarSolapaActiva, vehiculoActivo } = usarVehiculo();
  const { tienePermiso } = usarAutenticacion();

  const puedeVerAdmin =
    tienePermiso('AUDITORIA_VER') ||
    tienePermiso('SEGURIDAD_GESTIONAR_USUARIOS') ||
    tienePermiso('SEGURIDAD_GESTIONAR_PERMISOS') ||
    tienePermiso('CATALOGO_ADMINISTRAR');

  const cantidadAlertasCriticas =
    vehiculoActivo?.ComponentesDesgaste?.filter((c) => c.DesgasteAcumulado >= 80.0).length || 0;

  const elementosMenu: Array<{ id: SolapaActiva; etiqueta: string; icono: any; badge: number }> = [
    { id: 'garaje', etiqueta: 'Mi Garaje', icono: LayoutDashboard, badge: 0 },
    { id: 'workbench', etiqueta: 'Taller Workbench', icono: Wrench, badge: 0 },
    { id: 'tienda', etiqueta: 'Tienda Oficial (ML)', icono: ShoppingBag, badge: 0 },
    { id: 'mantenimiento', etiqueta: 'Route Tracker', icono: Compass, badge: cantidadAlertasCriticas },
    { id: 'reportes', etiqueta: 'Reportes A02', icono: BarChart3, badge: 0 },
    ...(puedeVerAdmin ? [{ id: 'administracion' as SolapaActiva, etiqueta: 'Seguridad & Admin', icono: ShieldAlert, badge: 0 }] : []),
  ];

  return (
    <aside
      className="glass-panel sidebar-container"
      style={{
        width: '245px',
        display: 'flex',
        flexDirection: 'column',
        gap: '0.75rem',
        padding: '1.25rem 0.75rem',
        height: 'fit-content',
        position: 'sticky',
        top: '6rem',
        flexShrink: 0,
      }}
    >
      <div style={{ padding: '0 0.5rem 0.75rem', borderBottom: '1px solid var(--card-border)' }}>
        <span
          style={{
            fontSize: '0.7rem',
            textTransform: 'uppercase',
            letterSpacing: '0.08em',
            color: 'var(--text-secondary)',
            fontWeight: 700,
          }}
        >
          Navegación Principal
        </span>
      </div>

      <nav style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem' }}>
        {elementosMenu.map((item) => {
          const Icono = item.icono;
          const estaActiva = solapaActiva === item.id;

          return (
            <button
              key={item.id}
              onClick={() => cambiarSolapaActiva(item.id)}
              style={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'space-between',
                gap: '0.75rem',
                padding: '0.75rem 1rem',
                borderRadius: '8px',
                border: 'none',
                background: estaActiva ? 'rgba(249, 115, 22, 0.12)' : 'transparent',
                borderLeft: estaActiva ? '3px solid var(--accent-color)' : '3px solid transparent',
                color: estaActiva ? 'var(--accent-color)' : 'var(--text-secondary)',
                fontWeight: estaActiva ? 600 : 500,
                fontSize: '0.9rem',
                fontFamily: 'inherit',
                cursor: 'pointer',
                textAlign: 'left',
                transition: 'all 0.2s ease',
              }}
            >
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
                <Icono size={18} />
                <span>{item.etiqueta}</span>
              </div>

              {item.badge > 0 && (
                <span
                  style={{
                    background: 'var(--danger-color)',
                    color: '#fff',
                    fontSize: '0.68rem',
                    fontWeight: 700,
                    padding: '0.1rem 0.45rem',
                    borderRadius: '999px',
                  }}
                  title={`${item.badge} alerta(s) de mantenimiento crítico`}
                >
                  {item.badge}
                </span>
              )}
            </button>
          );
        })}
      </nav>

      <div
        style={{
          marginTop: '1.75rem',
          padding: '0.75rem 0.5rem 0',
          borderTop: '1px solid var(--card-border)',
          textAlign: 'center',
        }}
      >
        <span style={{ fontSize: '0.7rem', color: 'var(--text-secondary)' }}>4ME Engine v6.0 • Seguridad Pro</span>
      </div>
    </aside>
  );
};

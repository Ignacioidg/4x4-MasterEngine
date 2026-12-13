import React from 'react';
import { BarChart3, Gauge, Layers } from 'lucide-react';
import { usarVehiculo } from '../../contextos/ContextoVehiculo';

export const SolapaReportes: React.FC = () => {
  const { vehiculos, vehiculoActivo, catalogoAccesorios, reglasCompatibilidad, configuracionesGuardadas } = usarVehiculo();

  const vehiculo = vehiculoActivo || vehiculos[0] || null;
  const componentes = vehiculo?.ComponentesDesgaste || [];
  const trayectos = vehiculo?.Trayectos || [];

  // Reporte 1: Cruce de kilometraje real vs equivalente por severidad de terreno
  const resumenSuelos = [
    { nombre: 'Asfalto (1.0x)', tipo: 0, factor: 1.0, color: '#3b82f6' },
    { nombre: 'Arena (1.5x)', tipo: 1, factor: 1.5, color: '#f59e0b' },
    { nombre: 'Barro (2.0x)', tipo: 2, factor: 2.0, color: '#a855f7' },
    { nombre: 'Piedra (2.5x)', tipo: 3, factor: 2.5, color: '#ef4444' },
  ].map((s) => {
    const kmReales = trayectos
      .filter((t) => Number(t.Suelo ?? t.TipoSuelo ?? -1) === s.tipo)
      .reduce((acc, t) => acc + (t.Kilometros || 0), 0);
    return { ...s, kmReales, kmEquiv: kmReales * s.factor };
  });

  // Reporte 2: Cruce por categoría de Accesorios vs Equipamiento Activo vs Reglas (Requisito/Incompatibilidad)
  const categoriasUnicas = Array.from(new Set(catalogoAccesorios.map((a) => a.Categoria || 'General')));
  const equipadosIds = new Set((vehiculo?.AccesoriosEquipados || []).map((a) => a.Id));

  const datosCategorias = categoriasUnicas.map((cat) => {
    const piezasCat = catalogoAccesorios.filter((a) => (a.Categoria || 'General') === cat);
    const idsCat = new Set(piezasCat.map((a) => a.Id));
    const equipadas = piezasCat.filter((a) => equipadosIds.has(a.Id)).length;
    const reqs = reglasCompatibilidad.filter((r) => {
      const tipo = String(r.Tipo);
      return (tipo === 'Requisito' || tipo === '1') && (idsCat.has(r.ComponenteOrigenId) || idsCat.has(r.ComponenteDestinoId));
    }).length;
    const incomp = reglasCompatibilidad.filter((r) => {
      const tipo = String(r.Tipo);
      return (tipo === 'Incompatibilidad' || tipo === '2') && (idsCat.has(r.ComponenteOrigenId) || idsCat.has(r.ComponenteDestinoId));
    }).length;

    return {
      categoria: cat,
      catalogo: piezasCat.length,
      equipadas,
      requisitos: reqs,
      incompatibilidades: incomp,
    };
  });

  const maxValorCat = Math.max(1, ...datosCategorias.map((d) => Math.max(d.catalogo, d.requisitos + d.incompatibilidades, 1)));

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      {/* Encabezado KPIs Generales */}
      <div className="glass-panel">
        <div className="panel-header" style={{ marginBottom: '1rem' }}>
          <div className="panel-title">
            <BarChart3 size={20} color="var(--accent-color)" />
            <span>Reportes Analíticos y Estadísticas Cruzadas (Punto A02)</span>
          </div>
          <span style={{ fontSize: '0.76rem', color: 'var(--text-secondary)' }}>
            {vehiculo ? `Unidad activa: ${vehiculo.Marca} ${vehiculo.Modelo} (${vehiculo.Patente})` : 'Vista global de flota'}
          </span>
        </div>

        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(180px, 1fr))', gap: '1rem' }}>
          <div style={{ background: 'rgba(255,255,255,0.03)', border: '1px solid var(--card-border)', borderRadius: '10px', padding: '0.9rem' }}>
            <div style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>Vehículos Monitoreados</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700, color: '#fff' }}>{vehiculos.length}</div>
          </div>
          <div style={{ background: 'rgba(255,255,255,0.03)', border: '1px solid var(--card-border)', borderRadius: '10px', padding: '0.9rem' }}>
            <div style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>Trayectos Registrados</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700, color: 'var(--accent-color)' }}>{trayectos.length}</div>
          </div>
          <div style={{ background: 'rgba(255,255,255,0.03)', border: '1px solid var(--card-border)', borderRadius: '10px', padding: '0.9rem' }}>
            <div style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>Builds Guardadas</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700, color: '#60a5fa' }}>{configuracionesGuardadas.length}</div>
          </div>
          <div style={{ background: 'rgba(255,255,255,0.03)', border: '1px solid var(--card-border)', borderRadius: '10px', padding: '0.9rem' }}>
            <div style={{ fontSize: '0.75rem', color: 'var(--text-secondary)' }}>Reglas de Ingeniería</div>
            <div style={{ fontSize: '1.5rem', fontWeight: 700, color: 'var(--success-color)' }}>{reglasCompatibilidad.length}</div>
          </div>
        </div>
      </div>

      {/* Reporte 1: Desgaste por Componente + Severidad de Terrenos */}
      <div className="glass-panel" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
        <div className="panel-header" style={{ marginBottom: 0 }}>
          <div className="panel-title">
            <Gauge size={18} color="var(--accent-color)" />
            <span>Reporte A02-1: Desgaste por Componente vs Umbral Crítico (80%) y Severidad por Suelo</span>
          </div>
        </div>

        {componentes.length === 0 ? (
          <p style={{ color: 'var(--text-secondary)', fontSize: '0.88rem' }}>
            Registre o seleccione un vehículo en Mi Garaje para visualizar su curva de desgaste.
          </p>
        ) : (
          <div style={{ overflowX: 'auto' }}>
            <svg viewBox="0 0 760 260" style={{ width: '100%', maxHeight: '280px' }}>
              <line x1="70" y1="205" x2="730" y2="205" stroke="#475569" strokeWidth="1.5" />
              <line x1="70" y1="25" x2="70" y2="205" stroke="#475569" strokeWidth="1.5" />
              {/* Línea Umbral Crítico 80% */}
              <line x1="70" y1={205 - 0.8 * 165} x2="730" y2={205 - 0.8 * 165} stroke="#ef4444" strokeWidth="1.5" strokeDasharray="5,4" />
              <text x="726" y={199 - 0.8 * 165} textAnchor="end" fontSize="11" fill="#fca5a5" fontWeight="600">
                Umbral Crítico (80%)
              </text>

              {[0, 25, 50, 75, 100].map((v) => {
                const y = 205 - (v / 100) * 165;
                return (
                  <g key={v}>
                    <line x1="66" y1={y} x2="730" y2={y} stroke="rgba(255,255,255,0.06)" />
                    <text x="60" y={y + 4} textAnchor="end" fontSize="11" fill="#94a3b8">
                      {v}%
                    </text>
                  </g>
                );
              })}

              {componentes.map((comp, idx) => {
                const pct = Math.min(100, Math.max(0, Number(comp.DesgasteAcumulado || 0)));
                const barH = (pct / 100) * 165;
                const x = 120 + idx * 210;
                const fill = pct >= 80 ? '#ef4444' : pct >= 50 ? '#f59e0b' : '#22c55e';
                return (
                  <g key={comp.Id}>
                    <rect x={x} y={205 - barH} width="84" height={Math.max(3, barH)} rx="6" fill={fill} />
                    <text x={x + 42} y={197 - barH} textAnchor="middle" fontSize="12" fontWeight="700" fill="#f8fafc">
                      {pct.toFixed(1)}%
                    </text>
                    <text x={x + 42} y="226" textAnchor="middle" fontSize="11" fill="#e2e8f0" fontWeight="600">
                      {comp.Nombre.length > 24 ? `${comp.Nombre.slice(0, 22)}…` : comp.Nombre}
                    </text>
                  </g>
                );
              })}
            </svg>
          </div>
        )}

        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(160px, 1fr))', gap: '0.75rem' }}>
          {resumenSuelos.map((s) => (
            <div key={s.tipo} style={{ padding: '0.75rem', borderRadius: '8px', background: 'rgba(255,255,255,0.03)', borderLeft: `3px solid ${s.color}` }}>
              <div style={{ fontSize: '0.78rem', fontWeight: 600, color: '#fff' }}>{s.nombre}</div>
              <div style={{ fontSize: '0.74rem', color: 'var(--text-secondary)', marginTop: '0.25rem' }}>
                {s.kmReales.toFixed(0)} km reales &rarr; <strong style={{ color: '#e2e8f0' }}>{s.kmEquiv.toFixed(0)} km equiv.</strong>
              </div>
            </div>
          ))}
        </div>
      </div>

      {/* Reporte 2: Catálogo, Equipamiento y Reglas por Categoría */}
      <div className="glass-panel" style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
        <div className="panel-header" style={{ marginBottom: 0 }}>
          <div className="panel-title">
            <Layers size={18} color="var(--accent-color)" />
            <span>Reporte A02-2: Catálogo de Accesorios, Equipamiento Activo y Reglas por Categoría</span>
          </div>
        </div>

        <div style={{ overflowX: 'auto' }}>
          <svg viewBox="0 0 760 265" style={{ width: '100%', maxHeight: '280px' }}>
            <line x1="60" y1="200" x2="730" y2="200" stroke="#475569" strokeWidth="1.5" />
            <line x1="60" y1="25" x2="60" y2="200" stroke="#475569" strokeWidth="1.5" />

            {datosCategorias.map((d, idx) => {
              const step = 650 / Math.max(1, datosCategorias.length);
              const baseX = 80 + idx * step;
              const hCat = (d.catalogo / maxValorCat) * 155;
              const hReq = (d.requisitos / maxValorCat) * 155;
              const hInc = (d.incompatibilidades / maxValorCat) * 155;
              return (
                <g key={d.categoria}>
                  <rect x={baseX} y={200 - hCat} width="20" height={Math.max(2, hCat)} rx="3" fill="#3b82f6" />
                  <text x={baseX + 10} y={194 - hCat} textAnchor="middle" fontSize="10" fill="#93c5fd">{d.catalogo}</text>

                  <rect x={baseX + 24} y={200 - hReq} width="20" height={Math.max(2, hReq)} rx="3" fill="#f59e0b" />
                  <text x={baseX + 34} y={194 - hReq} textAnchor="middle" fontSize="10" fill="#fde68a">{d.requisitos}</text>

                  <rect x={baseX + 48} y={200 - hInc} width="20" height={Math.max(2, hInc)} rx="3" fill="#ef4444" />
                  <text x={baseX + 58} y={194 - hInc} textAnchor="middle" fontSize="10" fill="#fca5a5">{d.incompatibilidades}</text>

                  <text x={baseX + 34} y="220" textAnchor="middle" fontSize="11" fill="#e2e8f0" fontWeight="600">
                    {d.categoria}
                  </text>
                  <text x={baseX + 34} y="235" textAnchor="middle" fontSize="9.5" fill="#94a3b8">
                    ({d.equipadas} equip.)
                  </text>
                </g>
              );
            })}

            {/* Leyenda */}
            <rect x="160" y="246" width="12" height="12" rx="2" fill="#3b82f6" />
            <text x="177" y="256" fontSize="11" fill="#cbd5e1">En Catálogo</text>
            <rect x="290" y="246" width="12" height="12" rx="2" fill="#f59e0b" />
            <text x="307" y="256" fontSize="11" fill="#cbd5e1">Reglas Requisito</text>
            <rect x="440" y="246" width="12" height="12" rx="2" fill="#ef4444" />
            <text x="457" y="256" fontSize="11" fill="#cbd5e1">Incompatibilidades</text>
          </svg>
        </div>
      </div>
    </div>
  );
};

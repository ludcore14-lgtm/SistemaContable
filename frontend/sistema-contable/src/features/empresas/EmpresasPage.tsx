import ImagenEmpresa from '../../components/ImagenEmpresa'
import ModalFormulario from '../../components/ModalFormulario'
import '../../components/documentosOperacion.css'
import { useCallback, useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { empresasApi } from '../../api/empresas'
import type { Empresa, EmpresaForm } from '../../api/empresas'

const emptyForm: EmpresaForm = { nombre: '', nit: '', regimenIva: 'SinConfigurar' }

function App() {
  const [empresas, setEmpresas] = useState<Empresa[]>([])
  const [form, setForm] = useState<EmpresaForm>(emptyForm)
  const [editingId, setEditingId] = useState<string | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [isSaving, setIsSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  const loadEmpresas = useCallback(async () => {
    setIsLoading(true)
    setError(null)
    try {
      setEmpresas(await empresasApi.listar())
    } catch (error) {
      setError(error instanceof Error ? error.message : 'No se pudo conectar con la API.')
    } finally {
      setIsLoading(false)
    }
  }, [])

  useEffect(() => {
    // The API request is intentionally initiated when the screen is opened.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    void loadEmpresas()
  }, [loadEmpresas])

  function resetForm() {
    setForm(emptyForm)
    setEditingId(null)
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setIsSaving(true)
    setError(null)
    setNotice(null)
    const isEditing = editingId !== null

    try {
      await empresasApi.guardar(form, editingId)
      resetForm()
      setNotice(isEditing ? 'Empresa actualizada correctamente.' : 'Empresa creada correctamente.')
      await loadEmpresas()
    } catch (error) {
      setError(error instanceof Error ? error.message : 'No fue posible guardar la empresa.')
    } finally {
      setIsSaving(false)
    }
  }

  function startEdit(empresa: Empresa) {
    setEditingId(empresa.id)
    setForm({ codigoInstitucion: empresa.codigoInstitucion ?? '', nombre: empresa.nombre, nit: empresa.nit ?? '', regimenIva: empresa.regimenIva })
    setError(null)
    setNotice(null)
    window.scrollTo({ top: 0, behavior: 'smooth' })
  }

  async function deactivate(empresa: Empresa) {
    if (!window.confirm(`¿Deseas desactivar "${empresa.nombre}"?`)) return
    setError(null)
    setNotice(null)
    try {
      await empresasApi.desactivar(empresa.id)
      setNotice('Empresa desactivada correctamente.')
      await loadEmpresas()
    } catch (error) {
      setError(error instanceof Error ? error.message : 'No fue posible desactivar la empresa.')
    }
  }

  return (
    <main className="app-shell documento-operacion">
      <header className="topbar">
        <div><p className="eyebrow">Sistema contable</p><h1>Empresas</h1><p className="subtitle">Administra las empresas que usarán el sistema.</p></div>
        <div className="api-status">{isLoading ? 'Consultando…' : error ? 'Revisar conexión u operación' : 'Empresas cargadas'}</div>
      </header>

      <section className="inicio-panel"><h2>Imagen de la empresa activa</h2><ImagenEmpresa editar/></section><section className="workspace">
        <ModalFormulario titulo="Registrar / editar" inicialmenteAbierto={false}><form className="empresa-form" onSubmit={handleSubmit}>
          <div className="form-heading">
            <div><p className="eyebrow">{editingId ? 'Edición' : 'Nueva empresa'}</p><h2>{editingId ? 'Actualizar empresa' : 'Registrar empresa'}</h2></div>
            {editingId && <button className="link-button" type="button" onClick={resetForm}>Cancelar</button>}
          </div>
          <label>Nombre de la empresa
            <input autoFocus required minLength={2} maxLength={200} value={form.nombre} onChange={(event) => setForm({ ...form, nombre: event.target.value })} placeholder="Ej. Comercializadora Central, S.A." />
          </label>
          <label>Identificador de institución <small>Único; si se deja vacío al crear, se genera automáticamente</small><input maxLength={64} value={form.codigoInstitucion ?? ''} onChange={event => setForm({ ...form, codigoInstitucion: event.target.value })} placeholder="Ej. OPTICA-CENTRAL" /></label>
          <label>NIT <small>Opcional</small>
            <input maxLength={25} value={form.nit} onChange={(event) => setForm({ ...form, nit: event.target.value })} placeholder="Ej. 1234567-8" />
          </label>
          <label>Régimen de IVA<select value={form.regimenIva} onChange={e=>setForm({...form,regimenIva:e.target.value})}><option value="SinConfigurar">Sin configurar</option><option value="General">Régimen general</option><option value="Pequeno">Pequeño contribuyente</option></select></label>
          <button className="primary-button" disabled={isSaving} type="submit">{isSaving ? 'Guardando…' : editingId ? 'Guardar cambios' : 'Crear empresa'}</button>
        </form></ModalFormulario>

        <section className="empresa-list" aria-live="polite">
          <div className="list-heading"><div><p className="eyebrow">Directorio</p><h2>Empresas activas</h2></div><span className="count">{empresas.length}</span></div>
          {error && <p className="message error">{error}</p>}
          {notice && <p className="message success">{notice}</p>}
          {isLoading ? <p className="empty-state">Cargando empresas…</p> : empresas.length === 0 ? <p className="empty-state">{error ? 'No se pudo cargar el directorio. Reintenta la consulta.' : 'Aún no hay empresas registradas.'}{error && <button type="button" onClick={() => void loadEmpresas()}>Reintentar</button>}</p> : (
            <div className="table-wrap"><table><thead><tr><th>Empresa</th><th>Identificador / acceso</th><th>NIT</th><th>Creada</th><th aria-label="Acciones"></th></tr></thead><tbody>
              {empresas.map((empresa) => <tr key={empresa.id}><td><strong>{empresa.nombre}</strong><span className="status">Activa</span></td><td><strong>{empresa.codigoInstitucion}</strong><button type="button" onClick={() => { const url = new URL(window.location.href); url.search = ''; url.hash = ''; url.searchParams.set('institucion', empresa.codigoInstitucion ?? ''); void navigator.clipboard.writeText(url.href).then(() => setNotice('Enlace de acceso copiado.')).catch(() => setNotice('Enlace de acceso: ' + url.href)) }}>Copiar enlace</button></td><td>{empresa.nit ?? '—'}</td><td>{new Intl.DateTimeFormat('es-GT', { dateStyle: 'medium' }).format(new Date(empresa.createdAtUtc))}</td><td className="actions"><button type="button" onClick={() => startEdit(empresa)}>Editar</button><button className="danger" type="button" onClick={() => void deactivate(empresa)}>Desactivar</button></td></tr>)}
            </tbody></table></div>
          )}
        </section>
      </section>
    </main>
  )
}

export default App



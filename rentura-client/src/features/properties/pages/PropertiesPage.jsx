import { useCallback, useEffect, useState } from 'react'
import { CirclePlus, Layers3, X } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { Button } from '../../../shared/components/ui/Button'
import { Card, CardBody, CardHeader } from '../../../shared/components/ui/Card'
import { IconButton } from '../../../shared/components/ui/IconButton'
import { SectionHeader } from '../../../shared/components/ui/SectionHeader'
import { StatStrip } from '../../../shared/components/ui/StatStrip'
import { FormSelect } from '../../../shared/components/ui/Select'
import { Notice } from '../../../shared/components/ui/Notice'
import { Spinner } from '../../../shared/components/ui/Spinner'
import { EmptyState } from '../../../shared/components/EmptyState'
import { WorkspaceSkeleton } from '../../../shared/components/ui/WorkspaceSkeleton'
import { SearchField } from '../../../shared/components/ui/SearchField'
import { PropertySummaryRow } from '../../../shared/components/PropertySummaryRow'
import { formatCurrency } from '../../../shared/i18n/locale'
import { propertyService } from '../infrastructure/propertyService'
import { useProperties } from '../hooks/useProperties'

export function PropertiesPage() {
  const location = useLocation()
  const navigate = useNavigate()
  const {
    properties,
    loading,
    error,
    includeInactive,
    setIncludeInactive,
    createProperty,
    updateProperty,
    archiveProperty,
  } = useProperties()
  const [showPropertyForm, setShowPropertyForm] = useState(
    () => location.state?.openCreate === true,
  )
  const [editingProperty, setEditingProperty] = useState(null)
  const [unitProperty, setUnitProperty] = useState(null)
  const [archiveConfirmation, setArchiveConfirmation] = useState(null)
  const [searchQuery, setSearchQuery] = useState('')
  const activeProperties = properties.filter((property) => property.status === 'ACTIVE')
  const unitCount = properties.reduce((total, property) => total + property.units, 0)
  const occupiedCount = properties.reduce((total, property) => total + property.occupied, 0)
  const normalizedSearch = searchQuery.trim().toLocaleLowerCase('es-AR')
  const visibleProperties = properties.filter((property) =>
    `${property.name} ${property.address} ${property.city}`
      .toLocaleLowerCase('es-AR')
      .includes(normalizedSearch),
  )

  useEffect(() => {
    if (location.state?.openCreate) {
      navigate(location.pathname, { replace: true, state: null })
    }
  }, [location.pathname, location.state, navigate])

  async function submitProperty(values) {
    const result = editingProperty
      ? await updateProperty(editingProperty.id, values)
      : await createProperty(values)
    if (result) {
      setShowPropertyForm(false)
      setEditingProperty(null)
    }
  }

  async function togglePropertyArchive(property) {
    const result =
      property.status === 'ACTIVE'
        ? await archiveProperty(property.id)
        : await updateProperty(property.id, { status: 'ACTIVE' })
    if (result) setArchiveConfirmation(null)
  }

  if (loading) {
    return <WorkspaceSkeleton label="Cargando propiedades…" />
  }

  return (
    <section className="mx-auto max-w-[1440px] space-y-6 px-5 py-8 sm:space-y-8 sm:px-8 lg:px-12">
      <SectionHeader
        as="h1"
        description="Administra inmuebles y sus unidades desde tu organización."
        title="Mis propiedades"
      >
        <Button
          onClick={() => {
            setEditingProperty(null)
            setShowPropertyForm((current) => !current)
          }}
        >
          <CirclePlus
            aria-hidden="true"
            size={17}
            strokeWidth={1.8}
          />
          Nueva propiedad
        </Button>
      </SectionHeader>

      {error && <Notice kind="error">{error}</Notice>}

      {(showPropertyForm || editingProperty) && (
        <PropertyForm
          key={editingProperty?.id ?? 'new-property'}
          initialValues={editingProperty}
          onCancel={() => {
            setShowPropertyForm(false)
            setEditingProperty(null)
          }}
          onSubmit={submitProperty}
        />
      )}

      {unitProperty && (
        <UnitManager
          key={unitProperty.id}
          onClose={() => setUnitProperty(null)}
          property={unitProperty}
        />
      )}

      <StatStrip
        items={[
          { label: 'Propiedades activas', value: activeProperties.length },
          { label: 'Unidades visibles', value: unitCount },
          { label: 'Unidades ocupadas', value: occupiedCount },
        ]}
        label="Resumen de cartera"
      />

      <section aria-label="Listado de propiedades">
        <div className="mb-4 grid gap-3 sm:grid-cols-[minmax(0,1fr)_auto] sm:items-end">
          <SearchField
            className="sm:max-w-md"
            id="property-search"
            label="Buscar propiedades"
            onChange={(event) => setSearchQuery(event.target.value)}
            placeholder="Nombre, dirección o ciudad"
            value={searchQuery}
          />
          <label className="inline-flex min-h-11 cursor-pointer items-center gap-2 text-sm text-[var(--text-secondary)]">
            <input
              checked={includeInactive}
              className="size-4 accent-[var(--brand-forest)]"
              onChange={(event) => setIncludeInactive(event.target.checked)}
              type="checkbox"
            />
            Mostrar archivadas
          </label>
        </div>
        {visibleProperties.length ? (
          <div className="divide-y divide-[var(--border)] border-y border-[var(--border)]">
            {visibleProperties.map((property) => (
              <PropertyCard
                key={property.id}
                onArchive={() => togglePropertyArchive(property)}
                onCancelArchive={() => setArchiveConfirmation(null)}
                onEdit={() => {
                  setShowPropertyForm(false)
                  setEditingProperty(property)
                }}
                onManageUnits={() => setUnitProperty(property)}
                onRequestArchive={() => setArchiveConfirmation(property.id)}
                property={property}
                showArchiveConfirmation={archiveConfirmation === property.id}
              />
            ))}
          </div>
        ) : (
          <EmptyState
            description={
              properties.length
                ? 'Prueba con otro nombre, dirección o ciudad.'
                : includeInactive
                  ? 'Crea una propiedad para empezar a organizar sus unidades.'
                  : 'No hay propiedades activas. Puedes activar Mostrar archivadas o crear una nueva.'
            }
            title={properties.length ? 'Sin coincidencias' : 'Aún no hay propiedades'}
          />
        )}
      </section>
    </section>
  )
}

function PropertyForm({ initialValues, onSubmit, onCancel }) {
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm({
    defaultValues: {
      name: initialValues?.name ?? '',
      address: initialValues?.address ?? '',
      city: initialValues?.city ?? '',
    },
  })

  return (
    <Card aria-label={initialValues ? 'Editar propiedad' : 'Crear propiedad'}>
      <CardHeader>
        <div className="flex items-start justify-between gap-4">
          <div>
            <h3 className=" text-xl  text-[var(--brand-ink)]">
              {initialValues ? 'Editar propiedad' : 'Nueva propiedad'}
            </h3>
            <p className="mt-1 text-sm text-[var(--text-secondary)]">
              Completa los datos básicos del inmueble.
            </p>
          </div>
          <IconButton
            label="Cerrar formulario"
            onClick={onCancel}
          >
            <X
              aria-hidden="true"
              size={18}
            />
          </IconButton>
        </div>
      </CardHeader>
      <CardBody>
        <form
          className="grid gap-4 sm:grid-cols-2"
          onSubmit={handleSubmit(onSubmit)}
        >
          <FormField
            error={errors.name?.message}
            id="property-name"
            label="Nombre"
            {...register('name', {
              required: 'Ingresa un nombre.',
              maxLength: { value: 120, message: 'Máximo 120 caracteres.' },
            })}
          />
          <FormField
            error={errors.address?.message}
            id="property-address"
            label="Dirección"
            {...register('address', {
              required: 'Ingresa una dirección.',
              maxLength: { value: 255, message: 'Máximo 255 caracteres.' },
            })}
          />
          <FormField
            error={errors.city?.message}
            id="property-city"
            label="Ciudad"
            {...register('city', {
              required: 'Ingresa una ciudad.',
              maxLength: { value: 120, message: 'Máximo 120 caracteres.' },
            })}
          />
          <div className="flex items-end justify-end gap-2 sm:col-span-2">
            <Button
              variant="secondary"
              onClick={onCancel}
              type="button"
            >
              Cancelar
            </Button>
            <Button
              disabled={isSubmitting}
              type="submit"
            >
              {isSubmitting ? 'Guardando…' : initialValues ? 'Guardar cambios' : 'Crear propiedad'}
            </Button>
          </div>
        </form>
      </CardBody>
    </Card>
  )
}

function UnitManager({ property, onClose }) {
  const [units, setUnits] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [includeInactive, setIncludeInactive] = useState(false)

  const loadUnits = useCallback(async () => {
    setError('')
    try {
      setUnits(await propertyService.listUnits(property.id, includeInactive))
    } catch (requestError) {
      setError(
        requestError.response?.data?.message ??
          'No pudimos cargar las unidades. Intenta nuevamente.',
      )
    } finally {
      setLoading(false)
    }
  }, [includeInactive, property.id])

  useEffect(() => {
    let active = true
    async function load() {
      try {
        const result = await propertyService.listUnits(property.id, includeInactive)
        if (active) setUnits(result)
      } catch (requestError) {
        if (active) {
          setError(
            requestError.response?.data?.message ??
              'No pudimos cargar las unidades. Intenta nuevamente.',
          )
        }
      } finally {
        if (active) setLoading(false)
      }
    }
    load()
    return () => {
      active = false
    }
  }, [includeInactive, property.id])

  async function perform(action) {
    setError('')
    try {
      await action()
      await loadUnits()
      return true
    } catch (requestError) {
      setError(
        requestError.response?.data?.message ?? 'No se pudo guardar el cambio. Intenta nuevamente.',
      )
      return false
    }
  }

  return (
    <Card aria-label={`Unidades de ${property.name}`}>
      <CardHeader>
        <div className="flex items-start justify-between gap-3">
          <div className="flex items-start gap-3">
            <span className="grid size-10 place-items-center bg-[var(--muted)] text-[var(--brand-green)]">
              <Layers3
                aria-hidden="true"
                size={19}
                strokeWidth={1.8}
              />
            </span>
            <div>
              <h3 className=" text-xl  text-[var(--brand-ink)]">Unidades · {property.name}</h3>
              <p className="mt-1 text-sm text-[var(--text-secondary)]">
                Administra alquiler y disponibilidad.
              </p>
            </div>
          </div>
          <IconButton
            label="Cerrar administración de unidades"
            onClick={onClose}
          >
            <X
              aria-hidden="true"
              size={18}
            />
          </IconButton>
        </div>
      </CardHeader>
      <CardBody>
        <UnitCreateForm
          disabled={property.status !== 'ACTIVE'}
          onCreate={(input) => perform(() => propertyService.createUnit(property.id, input))}
        />
        <label className="mt-4 inline-flex cursor-pointer items-center gap-2 text-sm text-[var(--text-secondary)]">
          <input
            checked={includeInactive}
            className="size-4 accent-[var(--brand-forest)]"
            onChange={(event) => setIncludeInactive(event.target.checked)}
            type="checkbox"
          />
          Mostrar unidades archivadas
        </label>
        {error && (
          <Notice
            className="mt-4"
            kind="error"
          >
            {error}
          </Notice>
        )}
        {loading ? (
          <Spinner
            className="mt-4"
            label="Cargando unidades…"
          />
        ) : units.length ? (
          <ul className="mt-4 divide-y divide-[var(--border)]">
            {units.map((unit) => (
              <UnitRow
                key={unit.id}
                onArchive={() => perform(() => propertyService.archiveUnit(unit.id))}
                onReactivate={() =>
                  perform(() => propertyService.updateUnit(unit.id, { status: 'AVAILABLE' }))
                }
                onSave={(input) => perform(() => propertyService.updateUnit(unit.id, input))}
                unit={unit}
              />
            ))}
          </ul>
        ) : (
          <EmptyState
            className="mt-4"
            description="Agrega las unidades para llevar su estado de ocupación."
            title="Esta propiedad aún no tiene unidades"
          />
        )}
      </CardBody>
    </Card>
  )
}

function UnitCreateForm({ onCreate, disabled }) {
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors, isSubmitting },
  } = useForm()
  if (disabled) {
    return (
      <p className="border-l-2 border-[var(--border-strong)] bg-[var(--muted)] p-3 text-sm text-[var(--text-secondary)]">
        Reactiva la propiedad para agregar unidades nuevas.
      </p>
    )
  }

  return (
    <form
      className="grid gap-3 bg-[var(--canvas)] p-4 sm:grid-cols-[1fr_1fr_auto] sm:items-end"
      onSubmit={handleSubmit(async (values) => {
        const created = await onCreate({ ...values, monthlyRent: Number(values.monthlyRent) })
        if (created !== false) reset()
      })}
    >
      <FormField
        error={errors.number?.message}
        id="new-unit-number"
        label="Número o identificador"
        placeholder="Ej.: 2A"
        {...register('number', {
          required: 'Indica el número de unidad.',
          maxLength: { value: 30, message: 'Máximo 30 caracteres.' },
        })}
      />
      <FormField
        error={errors.monthlyRent?.message}
        id="new-unit-rent"
        label="Alquiler mensual (ARS)"
        min="0.01"
        placeholder="0"
        step="0.01"
        type="number"
        {...register('monthlyRent', {
          required: 'Ingresa el alquiler mensual.',
          min: { value: 0.01, message: 'Debe ser mayor a cero.' },
        })}
      />
      <Button
        className="h-10"
        disabled={isSubmitting}
        type="submit"
      >
        {isSubmitting ? 'Agregando…' : 'Agregar unidad'}
      </Button>
    </form>
  )
}

function UnitRow({ unit, onSave, onArchive, onReactivate }) {
  const [editing, setEditing] = useState(false)
  const {
    register,
    handleSubmit,
    control,
    reset,
    formState: { isSubmitting, errors },
  } = useForm({
    defaultValues: { number: unit.number, monthlyRent: unit.monthlyRent, status: unit.status },
  })

  async function save(values) {
    const payload = {
      ...values,
      monthlyRent: Number(values.monthlyRent),
      ...(unit.status === 'OCCUPIED' ? { status: undefined } : {}),
    }
    const updated = await onSave(payload)
    if (updated !== false) {
      setEditing(false)
      reset(values)
    }
  }

  const statusLabel =
    unit.status === 'AVAILABLE'
      ? 'Disponible'
      : unit.status === 'OCCUPIED'
        ? 'Ocupada'
        : unit.status === 'MAINTENANCE'
          ? 'Mantenimiento'
          : 'Archivada'

  return (
    <li className="flex flex-col gap-3 py-4 sm:flex-row sm:items-center">
      {editing && unit.status !== 'INACTIVE' ? (
        <form
          className="grid flex-1 gap-3 sm:grid-cols-[1fr_1fr_1fr_auto_auto]"
          onSubmit={handleSubmit(save)}
        >
          <InlineField
            error={errors.number?.message}
            id={`unit-${unit.id}-number`}
            label="Unidad"
            {...register('number', {
              required: 'Indica el identificador de la unidad.',
              maxLength: { value: 30, message: 'Máximo 30 caracteres.' },
            })}
          />
          <InlineField
            error={errors.monthlyRent?.message}
            id={`unit-${unit.id}-rent`}
            label="Alquiler mensual"
            min="0.01"
            step="0.01"
            type="number"
            {...register('monthlyRent', {
              required: 'Ingresa el alquiler mensual.',
              min: { value: 0.01, message: 'Debe ser mayor a cero.' },
            })}
          />
          {unit.status === 'OCCUPIED' ? (
            <p className="self-end pb-2 text-xs text-[var(--text-secondary)]">
              Ocupada por contrato
            </p>
          ) : (
            <FormSelect
              control={control}
              id={`unit-${unit.id}-status`}
              label="Estado"
              name="status"
            >
              <option value="AVAILABLE">Disponible</option>
              <option value="MAINTENANCE">Mantenimiento</option>
              <option value="INACTIVE">Archivada</option>
            </FormSelect>
          )}
          <Button
            className="self-end"
            disabled={isSubmitting}
            size="sm"
            type="submit"
          >
            Guardar
          </Button>
          <Button
            className="self-end"
            onClick={() => setEditing(false)}
            size="sm"
            type="button"
            variant="secondary"
          >
            Cancelar
          </Button>
        </form>
      ) : (
        <>
          <span className="min-w-0 flex-1">
            <span className="block text-sm font-semibold text-[var(--brand-ink)]">
              Unidad {unit.number}
            </span>
            <span className="mt-1 block text-xs text-[var(--text-secondary)]">{statusLabel}</span>
          </span>
          <strong className="text-sm text-[var(--brand-ink)]">
            {formatCurrency(unit.monthlyRent)}
          </strong>
          {unit.status === 'INACTIVE' ? (
            <Button
              onClick={onReactivate}
              size="sm"
              variant="secondary"
            >
              Reactivar
            </Button>
          ) : (
            <>
              <Button
                onClick={() => setEditing(true)}
                size="sm"
                variant="secondary"
              >
                Editar
              </Button>
              {unit.status !== 'OCCUPIED' && (
                <Button
                  onClick={onArchive}
                  size="sm"
                  variant="ghost"
                >
                  Archivar
                </Button>
              )}
            </>
          )}
        </>
      )}
    </li>
  )
}

function PropertyCard({
  property,
  onEdit,
  onManageUnits,
  onArchive,
  onRequestArchive,
  onCancelArchive,
  showArchiveConfirmation,
}) {
  const occupancy = property.units ? Math.round((property.occupied / property.units) * 100) : 0

  return (
    <PropertySummaryRow
      actions={
        <>
          <Button
            onClick={onEdit}
            size="sm"
            variant="secondary"
          >
            Editar propiedad
          </Button>
          <Button
            onClick={onManageUnits}
            size="sm"
            variant="secondary"
          >
            Administrar unidades
          </Button>
          {property.status === 'ACTIVE' ? (
            showArchiveConfirmation ? (
              <span className="ml-auto inline-flex flex-wrap items-center gap-2 text-xs">
                <span className="text-[var(--text-secondary)]">¿Archivar esta propiedad?</span>
                <Button
                  onClick={onArchive}
                  size="sm"
                  variant="danger"
                >
                  Confirmar
                </Button>
                <Button
                  onClick={onCancelArchive}
                  size="sm"
                  variant="ghost"
                >
                  No, volver
                </Button>
              </span>
            ) : (
              <Button
                className="ml-auto"
                onClick={onRequestArchive}
                size="sm"
                variant="ghost"
              >
                Archivar
              </Button>
            )
          ) : (
            <Button
              className="ml-auto"
              onClick={onArchive}
              size="sm"
              variant="secondary"
            >
              Reactivar
            </Button>
          )}
        </>
      }
      address={`${property.address}, ${property.city}`}
      className="py-5"
      metrics={[
        { label: 'Unidades', value: property.units },
        { label: 'Ocupadas', value: property.occupied },
        { label: 'Ocupación', value: `${occupancy}%` },
      ]}
      name={property.name}
      statusLabel={property.status === 'ACTIVE' ? 'Activa' : 'Archivada'}
      statusTone={property.status === 'ACTIVE' ? 'active' : 'inactive'}
    />
  )
}

function FormField({ error, id, label, ...inputProps }) {
  return (
    <label
      className="block text-sm font-semibold text-[var(--text-primary)]"
      htmlFor={id}
    >
      {label}
      <input
        aria-describedby={error ? `${id}-error` : undefined}
        aria-invalid={Boolean(error)}
        className="mt-1.5 block w-full rounded-lg border border-[var(--border-strong)] bg-[var(--surface)] px-3.5 py-2.5 text-sm text-[var(--text-primary)] outline-none transition-[border-color,box-shadow] duration-[var(--duration-base)] placeholder:text-[var(--text-tertiary)] hover:border-[var(--brand-green)] focus:border-[var(--brand-forest)] focus:ring-2 focus:ring-[var(--brand-forest)]/15"
        id={id}
        {...inputProps}
      />
      {error && (
        <span
          className="mt-1 block text-xs font-normal text-[var(--accent-rose)]"
          id={`${id}-error`}
          role="alert"
        >
          {error}
        </span>
      )}
    </label>
  )
}

function InlineField({ error, id, label, ...inputProps }) {
  return (
    <label
      className="text-xs font-semibold text-[var(--text-secondary)]"
      htmlFor={id}
    >
      {label}
      <input
        aria-describedby={error ? `${id}-error` : undefined}
        aria-invalid={Boolean(error)}
        className="mt-1 block w-full rounded-lg border border-[var(--border-strong)] bg-[var(--surface)] px-3 py-2 text-sm font-normal text-[var(--text-primary)] outline-none transition-[border-color,box-shadow] duration-[var(--duration-base)] focus:border-[var(--brand-forest)] focus:ring-2 focus:ring-[var(--brand-forest)]/15"
        id={id}
        {...inputProps}
      />
      {error && (
        <span
          className="mt-1 block text-xs font-normal text-[var(--accent-rose)]"
          id={`${id}-error`}
          role="alert"
        >
          {error}
        </span>
      )}
    </label>
  )
}

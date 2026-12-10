import apiClient from '../../../shared/infrastructure/http/apiClient'
import type {
  CreatePropertyInput,
  CreateUnitInput,
  PropertyListItem,
  UnitListItem,
  UpdatePropertyInput,
  UpdateUnitInput,
} from '../types'

export const propertyService = {
  async getAll(includeInactive = false): Promise<PropertyListItem[]> {
    const { data } = await apiClient.get<PropertyListItem[]>('/properties', {
      params: { includeInactive },
    })
    return data
  },
  async create(input: CreatePropertyInput): Promise<PropertyListItem> {
    const { data } = await apiClient.post<PropertyListItem>('/properties', input)
    return data
  },
  async update(propertyId: string, input: UpdatePropertyInput): Promise<PropertyListItem> {
    const { data } = await apiClient.patch<PropertyListItem>(`/properties/${propertyId}`, input)
    return data
  },
  async archive(propertyId: string): Promise<PropertyListItem> {
    const { data } = await apiClient.delete<PropertyListItem>(`/properties/${propertyId}`)
    return data
  },
  async listUnits(propertyId: string, includeInactive = false): Promise<UnitListItem[]> {
    const { data } = await apiClient.get<UnitListItem[]>(`/properties/${propertyId}/units`, {
      params: { includeInactive },
    })
    return data
  },
  async createUnit(propertyId: string, input: CreateUnitInput): Promise<UnitListItem> {
    const { data } = await apiClient.post<UnitListItem>(
      `/properties/${propertyId}/units`,
      input,
    )
    return data
  },
  async updateUnit(unitId: string, input: UpdateUnitInput): Promise<UnitListItem> {
    const { data } = await apiClient.patch<UnitListItem>(`/units/${unitId}`, input)
    return data
  },
  async archiveUnit(unitId: string): Promise<UnitListItem> {
    const { data } = await apiClient.delete<UnitListItem>(`/units/${unitId}`)
    return data
  },
}

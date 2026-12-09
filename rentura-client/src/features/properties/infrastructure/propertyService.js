import apiClient from '../../../shared/infrastructure/http/apiClient'

export const propertyService = {
  async getAll(includeInactive = false) {
    const { data } = await apiClient.get('/properties', {
      params: { includeInactive },
    })
    return data
  },
  async create(input) {
    const { data } = await apiClient.post('/properties', input)
    return data
  },
  async update(propertyId, input) {
    const { data } = await apiClient.patch(`/properties/${propertyId}`, input)
    return data
  },
  async archive(propertyId) {
    const { data } = await apiClient.delete(`/properties/${propertyId}`)
    return data
  },
  async listUnits(propertyId, includeInactive = false) {
    const { data } = await apiClient.get(`/properties/${propertyId}/units`, {
      params: { includeInactive },
    })
    return data
  },
  async createUnit(propertyId, input) {
    const { data } = await apiClient.post(`/properties/${propertyId}/units`, input)
    return data
  },
  async updateUnit(unitId, input) {
    const { data } = await apiClient.patch(`/units/${unitId}`, input)
    return data
  },
  async archiveUnit(unitId) {
    const { data } = await apiClient.delete(`/units/${unitId}`)
    return data
  },
}

<template>
  <div>
    <h2>Pacientes</h2>
    <table v-if="pacientes.length">
      <thead>
        <tr>
          <th>#</th>
          <th>Nombre</th>
          <th>DNI</th>
          <th>Email</th>
          <th>Teléfono</th>
          <th>No-shows</th>
          <th>Bloqueado</th>
          <th>Acciones</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="p in pacientes" :key="p.id">
          <td>{{ p.id }}</td>
          <td>{{ p.nombreCompleto }}</td>
          <td>{{ p.dni }}</td>
          <td>{{ p.email }}</td>
          <td>{{ p.telefono }}</td>
          <td>{{ p.noShowCount }}</td>
          <td>
            <template v-if="p.bloqueado">
              <span style="color: #d32f2f; font-weight: 600">Sí</span>
              <span v-if="fechaDesbloqueo(p)" style="display: block; font-size: 11px; color: #666">
                hasta {{ formatFecha(fechaDesbloqueo(p)) }}
              </span>
            </template>
            <span v-else style="color: #388e3c">No</span>
          </td>
          <td>
            <button class="btn-danger" @click="eliminar(p.id)">Eliminar</button>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-else>No hay pacientes registrados.</p>
  </div>
</template>

<script>
import { pacientesApi, getErrorMessage } from '../services/api'

const DIAS_BLOQUEO = 30

export default {
  name: 'PacientesList',
  data() {
    return {
      pacientes: []
    }
  },
  async mounted() {
    try {
      const res = await pacientesApi.getAll()
      this.pacientes = res.data
    } catch (e) {
      alert(getErrorMessage(e))
    }
  },
  methods: {
    fechaDesbloqueo(p) {
      if (!p.fechaBloqueo) return null
      const d = new Date(p.fechaBloqueo)
      d.setDate(d.getDate() + DIAS_BLOQUEO)
      return d
    },
    formatFecha(d) {
      return d.toLocaleDateString('es-AR')
    },
    async eliminar(id) {
      try {
        await pacientesApi.delete(id)
        this.pacientes = this.pacientes.filter(p => p.id !== id)
      } catch (e) {
        alert(getErrorMessage(e))
      }
    }
  }
}
</script>

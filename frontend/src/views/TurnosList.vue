<template>
  <div>
    <h2>Turnos</h2>
    <table v-if="turnos.length">
      <thead>
        <tr>
          <th>#</th>
          <th>Paciente</th>
          <th>Médico</th>
          <th>Especialidad</th>
          <th>Fecha y hora</th>
          <th>Estado</th>
          <th>Motivo</th>
          <th>Acciones</th>
        </tr>
      </thead>
      <tbody>
        <tr v-for="turno in turnos" :key="turno.id">
          <td>{{ turno.id }}</td>
          <td>{{ turno.paciente?.nombreCompleto }}</td>
          <td>{{ turno.medico?.nombreCompleto }}</td>
          <td>{{ turno.medico?.especialidad }}</td>
          <td>{{ formatFecha(turno.fechaHora) }}</td>
          <td>
            <span :class="['badge', `badge-${turno.estado?.toLowerCase()}`]">{{ turno.estado }}</span>
          </td>
          <td class="td-motivo" :title="turno.motivo">{{ truncate(turno.motivo, 60) }}</td>
          <td>
            <router-link :to="`/turnos/${turno.id}`">Ver</router-link>
            <button
              v-if="esActivo(turno.estado)"
              class="btn-danger"
              style="margin-left: 8px"
              @click="cancelar(turno.id)"
            >Cancelar</button>
          </td>
        </tr>
      </tbody>
    </table>
    <p v-else>No hay turnos registrados.</p>
  </div>
</template>

<script>
import { turnosApi, getErrorMessage } from '../services/api'

export default {
  name: 'TurnosList',
  data() {
    return {
      turnos: []
    }
  },
  async mounted() {
    await this.cargar()
  },
  methods: {
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR')
    },
    esActivo(estado) {
      return estado === 'Pendiente' || estado === 'Confirmado'
    },
    truncate(s, n) {
      if (!s) return ''
      return s.length > n ? s.slice(0, n).trimEnd() + '…' : s
    },
    async cargar() {
      try {
        const res = await turnosApi.getAll()
        this.turnos = res.data
      } catch (e) {
        alert(getErrorMessage(e))
      }
    },
    async cancelar(id) {
      if (!confirm('¿Cancelar este turno? Si la cancelación es con menos de 24h de anticipación se registra como ausencia.')) {
        return
      }
      try {
        await turnosApi.cancelar(id)
        await this.cargar()
      } catch (e) {
        alert(getErrorMessage(e))
      }
    }
  }
}
</script>

<style scoped>
.badge {
  padding: 3px 10px;
  border-radius: 12px;
  font-size: 12px;
  font-weight: 600;
}
.badge-pendiente   { background: #fff3cd; color: #856404; }
.badge-confirmado  { background: #d4edda; color: #155724; }
.badge-cancelado   { background: #f8d7da; color: #721c24; }
.badge-atendido    { background: #d1ecf1; color: #0c5460; }
.badge-noshow      { background: #e2e3e5; color: #383d41; }
.td-motivo {
  max-width: 280px;
  white-space: normal;
  word-break: break-word;
}
</style>

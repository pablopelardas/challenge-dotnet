<template>
  <div>
    <router-link to="/turnos" style="font-size:14px; color:#1a73e8">← Volver a turnos</router-link>
    <div v-if="turno" class="card" style="margin-top: 20px; max-width: 560px">
      <h2>Turno #{{ turno.id }}</h2>
      <div class="detail-row"><span class="label">Paciente</span><span>{{ turno.paciente?.nombreCompleto }}</span></div>
      <div class="detail-row"><span class="label">DNI</span><span>{{ turno.paciente?.dni }}</span></div>
      <div class="detail-row"><span class="label">Médico</span><span>{{ turno.medico?.nombreCompleto }}</span></div>
      <div class="detail-row"><span class="label">Especialidad</span><span>{{ turno.medico?.especialidad }}</span></div>
      <div class="detail-row"><span class="label">Fecha y hora</span><span>{{ formatFecha(turno.fechaHora) }}</span></div>
      <div class="detail-row"><span class="label">Estado</span><span>{{ turno.estado }}</span></div>
      <div class="detail-row"><span class="label">Motivo</span><span>{{ turno.motivo }}</span></div>

      <div v-if="esActivo" style="margin-top: 24px">
        <div class="form-group">
          <label>Cambiar estado</label>
          <select v-model="nuevoEstado">
            <option v-for="e in estados" :key="e" :value="e">{{ e }}</option>
          </select>
          <p style="font-size: 12px; color: #666; margin-top: 6px">
            Para registrar una ausencia o cancelar, usá los botones específicos: aplican la política No-Show.
          </p>
        </div>
        <button @click="cambiarEstado" style="margin-bottom: 16px">Actualizar estado</button>
      </div>

      <div v-if="esActivo" style="display: flex; gap: 10px">
        <button class="btn-danger" @click="cancelar">Cancelar turno</button>
        <button v-if="puedeMarcarAusencia" @click="marcarAusencia">Marcar ausencia</button>
      </div>
      <p v-else style="margin-top: 24px; color: #666; font-size: 13px">
        Este turno está en estado terminal ({{ turno.estado }}) — no admite más cambios.
      </p>
    </div>
    <p v-else>Cargando...</p>
  </div>
</template>

<script>
import { turnosApi, getErrorMessage } from '../services/api'

export default {
  name: 'TurnoDetalle',
  data() {
    return {
      turno: null,
      nuevoEstado: 'Pendiente',
      estados: ['Pendiente', 'Confirmado', 'Atendido']
    }
  },
  computed: {
    esActivo() {
      return this.turno?.estado === 'Pendiente' || this.turno?.estado === 'Confirmado'
    },
    puedeMarcarAusencia() {
      if (!this.esActivo) return false
      return new Date(this.turno.fechaHora) < new Date()
    }
  },
  async mounted() {
    await this.cargar()
  },
  methods: {
    formatFecha(fecha) {
      return new Date(fecha).toLocaleString('es-AR')
    },
    async cargar() {
      try {
        const res = await turnosApi.getById(this.$route.params.id)
        this.turno = res.data
        this.nuevoEstado = this.turno.estado
      } catch (e) {
        alert(getErrorMessage(e))
      }
    },
    async cambiarEstado() {
      try {
        const res = await turnosApi.actualizarEstado(this.turno.id, { estado: this.nuevoEstado })
        this.turno = res.data
      } catch (e) {
        alert(getErrorMessage(e))
      }
    },
    async cancelar() {
      if (!confirm('¿Cancelar este turno? Si la cancelación es con menos de 24h de anticipación se registra como ausencia.')) {
        return
      }
      try {
        await turnosApi.cancelar(this.turno.id)
        await this.cargar()
      } catch (e) {
        alert(getErrorMessage(e))
      }
    },
    async marcarAusencia() {
      if (!confirm('¿Marcar al paciente como ausente? Suma una ausencia. Con 3, queda bloqueado 30 días.')) {
        return
      }
      try {
        await turnosApi.marcarAusencia(this.turno.id)
        await this.cargar()
      } catch (e) {
        alert(getErrorMessage(e))
      }
    }
  }
}
</script>

<style scoped>
.detail-row {
  display: flex;
  padding: 10px 0;
  border-bottom: 1px solid #f0f0f0;
  font-size: 14px;
}
.label {
  width: 130px;
  font-weight: 600;
  color: #666;
  flex-shrink: 0;
}
.detail-row > span:last-child {
  flex: 1;
  min-width: 0;
  overflow-wrap: anywhere;
}
</style>

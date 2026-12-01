<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { apiFetch } from '../config/api'

type InitialValuesResponse = {
  isSuccessful: boolean
  message?: string
  data?: {
    programCode: string
    divisionCode: string
    branchCode: string
    isBranchScoped: boolean
    branchList: Array<{ branchCode: string; branchName: string }>
  } | null
}
type LoanProposalResponse = {
  isSuccessful: boolean
  message?: string
  data?: LoanProposalRecord[] | null
}
type LoanProposalRecord = {
  loanProposalCode?: string | null
  memberNo?: string | null
  memberName?: string | null
  loanProductName?: string | null
  loanProductCode?: string | null
  proposedLoanAmount?: number | string | null
  proposalDate?: string | null
  status?: string | null
  branchCode?: string | null
  branchName?: string | null
}
type BranchOption = { code: string; name: string }
type Proposal = {
  id: string
  applicant: string
  product: string
  requestedAmount: number
  submittedAt: string
  status: string
  riskScore: number | null
}

function formatDateInput(date: Date) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function isValidDateInput(value: string) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false
  const [year, month, day] = value.split('-').map(Number)
  const date = new Date(Date.UTC(year, month - 1, day))
  return date.getUTCFullYear() === year && date.getUTCMonth() === month - 1 && date.getUTCDate() === day
}

function getDefaultProposalDateRange() {
  const today = new Date()
  const previousMonthLastDay = new Date(today.getFullYear(), today.getMonth(), 0).getDate()
  const from = new Date(
    today.getFullYear(),
    today.getMonth() - 1,
    Math.min(today.getDate(), previousMonthLastDay),
  )

  return {
    from: formatDateInput(from),
    to: formatDateInput(today),
  }
}

const defaultProposalDateRange = getDefaultProposalDateRange()
const proposals = ref<Proposal[]>([])
const searchQuery = ref('')
const statusFilter = ref('All statuses')
const proposalsPageSize = 30
const proposalsPage = ref(1)
const loading = ref(false)
const initialValuesLoading = ref(true)
const error = ref('')
const searched = ref(false)
const branchOptions = ref<BranchOption[]>([])
const isBranchScoped = ref(false)
const criteria = ref({
  programCode: '001',
  divisionCode: '01',
  branchCode: '',
  probableDisburseDateFrom: '',
  probableDisburseDateTo: '',
  proposalCreateDateFrom: defaultProposalDateRange.from,
  proposalCreateDateTo: defaultProposalDateRange.to,
})
const knownStatuses = ['Approved', 'In review', 'Documents pending', 'Declined']
const statuses = computed(() => {
  const uniqueStatuses = new Map<string, string>()
  knownStatuses.forEach(status => uniqueStatuses.set(status.toLowerCase(), status))
  proposals.value.forEach(proposal => {
    if (proposal.status) uniqueStatuses.set(proposal.status.toLowerCase(), proposal.status)
  })
  return [...uniqueStatuses.values()]
})
const filteredProposals = computed(() => {
  const query = searchQuery.value.trim().toLowerCase()
  return proposals.value.filter(proposal => {
    const matchesStatus = statusFilter.value === 'All statuses' || proposal.status === statusFilter.value
    const matchesQuery = !query || `${proposal.id} ${proposal.applicant} ${proposal.product}`.toLowerCase().includes(query)
    return matchesStatus && matchesQuery
  })
})
const totalProposalPages = computed(() => Math.max(1, Math.ceil(filteredProposals.value.length / proposalsPageSize)))
const visibleProposals = computed(() => {
  const start = (proposalsPage.value - 1) * proposalsPageSize
  return filteredProposals.value.slice(start, start + proposalsPageSize)
})
const firstVisibleProposal = computed(() => filteredProposals.value.length === 0 ? 0 : (proposalsPage.value - 1) * proposalsPageSize + 1)
const lastVisibleProposal = computed(() => Math.min(proposalsPage.value * proposalsPageSize, filteredProposals.value.length))
const approvedCount = computed(() => proposals.value.filter(proposal => proposal.status.toLowerCase() === 'approved').length)
const assessedProposals = computed(() => proposals.value.filter(proposal => proposal.riskScore !== null))
const loanProductCounts = computed(() => {
  const counts = new Map<string, number>()
  proposals.value.forEach(proposal => {
    if (proposal.product === '—') return
    counts.set(proposal.product, (counts.get(proposal.product) ?? 0) + 1)
  })
  return [...counts.entries()]
    .map(([name, count]) => ({ name, count }))
    .sort((left, right) => right.count - left.count || left.name.localeCompare(right.name))
})
const loanProductColors = ['#4385df', '#f97316', '#a78bfa', '#24a879', '#d85d63', '#d99827']
const loanProductDistribution = computed(() => {
  const total = loanProductCounts.value.reduce((sum, product) => sum + product.count, 0)
  let accumulatedCount = 0

  return loanProductCounts.value.map((product, index) => {
    const startAngle = total ? accumulatedCount / total * 360 : 0
    accumulatedCount += product.count
    const endAngle = total ? accumulatedCount / total * 360 : 0

    return {
      ...product,
      percent: total ? product.count / total * 100 : 0,
      color: loanProductColors[index % loanProductColors.length],
      startAngle,
      endAngle,
    }
  })
})
const totalLoanProductProposals = computed(() => loanProductCounts.value.reduce((sum, product) => sum + product.count, 0))
const loanProductDonutStyle = computed(() => ({
  background: `conic-gradient(${loanProductDistribution.value.map(product => `${product.color} ${product.startAngle}deg ${product.endAngle}deg`).join(', ')})`,
}))
const averageRisk = computed(() => {
  if (!assessedProposals.value.length) return null
  return Math.round(assessedProposals.value.reduce((sum, proposal) => sum + (proposal.riskScore ?? 0), 0) / assessedProposals.value.length)
})
const totalRequested = computed(() => proposals.value.reduce((sum, proposal) => sum + proposal.requestedAmount, 0))
const statusCounts = computed(() => statuses.value.map(status => ({
  label: status,
  count: proposals.value.filter(proposal => proposal.status.toLowerCase() === status.toLowerCase()).length,
  percent: proposals.value.length
    ? Math.round(proposals.value.filter(proposal => proposal.status.toLowerCase() === status.toLowerCase()).length / proposals.value.length * 100)
    : 0,
})))

watch([searchQuery, statusFilter], () => { proposalsPage.value = 1 })

async function readApiResponse<T extends { message?: string }>(response: Response, failureMessage: string): Promise<T> {
  const responseText = await response.text()
  let body: T

  try {
    body = JSON.parse(responseText) as T
  } catch {
    throw new Error(response.ok
      ? `${failureMessage} The API returned an invalid response.`
      : `${failureMessage} (HTTP ${response.status}).`)
  }

  if (!response.ok) throw new Error(body.message || `${failureMessage} (HTTP ${response.status}).`)
  return body
}

async function loadInitialValues() {
  try {
    const token = localStorage.getItem('ai-mis.access-token')
    if (!token) throw new Error('Sign in to load loan proposal search options.')

    const response = await apiFetch('/api/LoanProposal/initial-values', {
      headers: { Authorization: `Bearer ${token}` },
    })
    const body = await readApiResponse<InitialValuesResponse>(response, 'Search options could not be loaded.')
    if (!body.isSuccessful || !body.data) throw new Error(body.message || 'Search options could not be loaded.')

    criteria.value.programCode = body.data.programCode
    criteria.value.divisionCode = body.data.divisionCode
    criteria.value.branchCode = body.data.branchCode
    isBranchScoped.value = body.data.isBranchScoped
    branchOptions.value = body.data.branchList.map(branch => ({
      code: branch.branchCode,
      name: branch.branchName,
    }))
  } catch (exception) {
    error.value = exception instanceof Error ? exception.message : 'Search options could not be loaded.'
  } finally {
    initialValuesLoading.value = false
  }
}

async function loadProposals() {
  error.value = ''
  try {
    const probableFrom = criteria.value.probableDisburseDateFrom
    const probableTo = criteria.value.probableDisburseDateTo
    const proposalFrom = criteria.value.proposalCreateDateFrom
    const proposalTo = criteria.value.proposalCreateDateTo
    if (Boolean(probableFrom) !== Boolean(probableTo) || Boolean(proposalFrom) !== Boolean(proposalTo)) {
      throw new Error('Enter both start and end dates for each date range you use.')
    }
    if ([probableFrom, probableTo, proposalFrom, proposalTo].some(date => date && !isValidDateInput(date))) {
      throw new Error('Enter dates in the valid yyyy-MM-dd format.')
    }
    if (!probableFrom && !proposalFrom) {
      throw new Error('Enter a probable disbursement date range or proposal creation date range.')
    }
    if ((probableFrom && probableFrom > probableTo) || (proposalFrom && proposalFrom > proposalTo)) {
      throw new Error('Each date range must start on or before its end date.')
    }

    const token = localStorage.getItem('ai-mis.access-token')
    if (!token) throw new Error('Sign in to load loan proposals.')

    const params = new URLSearchParams({
      ProgramCode: criteria.value.programCode,
      DivisionCode: criteria.value.divisionCode,
      BranchCode: criteria.value.branchCode,
      ProbableDisburseDateFrom: probableFrom,
      ProbableDisburseDateTo: probableTo,
      ProposalCreateDateFrom: proposalFrom,
      ProposalCreateDateTo: proposalTo,
    })
    loading.value = true
    const response = await apiFetch(`/api/LoanProposal?${params}`, {
      headers: { Authorization: `Bearer ${token}` },
    })
    const body = await readApiResponse<LoanProposalResponse>(response, 'Loan proposals could not be loaded.')
    if (!body.isSuccessful) throw new Error(body.message || 'Loan proposals could not be loaded.')
    if (!Array.isArray(body.data)) throw new Error('The loan proposal API returned an invalid response.')

    proposals.value = body.data.map((record, index) => ({
      id: record.loanProposalCode || `Proposal ${index + 1}`,
      applicant: record.memberName || record.memberNo || '—',
      product: record.loanProductName || record.loanProductCode || '—',
      requestedAmount: Number(record.proposedLoanAmount) || 0,
      submittedAt: record.proposalDate?.slice(0, 10) ?? '',
      status: record.status || 'Unknown',
      riskScore: null,
    }))
    proposalsPage.value = 1
    searched.value = true
  } catch (exception) {
    error.value = exception instanceof Error ? exception.message : 'Loan proposals could not be loaded.'
  } finally {
    loading.value = false
  }
}

function formatCurrency(amount: number) {
  return new Intl.NumberFormat('en-BD', { style: 'currency', currency: 'BDT', maximumFractionDigits: 0 }).format(amount)
}

function formatDate(date: string) {
  if (!date) return '—'
  return new Intl.DateTimeFormat('en-BD', { day: 'numeric', month: 'short', year: 'numeric' }).format(new Date(`${date}T00:00:00`))
}

function riskLabel(score: number | null) {
  if (score === null) return 'Not provided'
  if (score >= 70) return 'High'
  if (score >= 40) return 'Moderate'
  return 'Low'
}

function statusClass(status: string) {
  const normalized = status.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')
  return ['approved', 'in-review', 'documents-pending', 'declined'].includes(normalized) ? normalized : 'other'
}

onMounted(() => { void loadInitialValues() })

</script>

<template>
  <main class="shell admin-shell loan-analysis-page" aria-labelledby="loan-analysis-title">
    <header class="loan-analysis-heading">
      <div>
        <p class="eyebrow">CREDIT PORTFOLIO</p>
        <h1 id="loan-analysis-title">Loan Proposal &amp; Assessment Analysis</h1>
        <p class="hint">Review proposal flow, assessment coverage, and risk indicators.</p>
      </div>
      <button class="secondary-button" type="button" :disabled="loading" @click="loadProposals">
        {{ loading ? 'Loading…' : 'Refresh proposals' }}
      </button>
    </header>

    <p v-if="error" class="error" role="alert">{{ error }}</p>
    <p v-if="loading && proposals.length === 0" class="hint" role="status">Loading loan proposals…</p>

    <section class="loan-analysis-panel loan-search-panel" aria-label="Search criteria">
      <h2>Search criteria</h2>
      <form class="loan-search-criteria" @submit.prevent="loadProposals">
        <label>
          Program code
          <input v-model="criteria.programCode" type="text" readonly />
        </label>
        <label>
          Division code
          <input v-model="criteria.divisionCode" type="text" readonly />
        </label>
        <label>
          Branch
          <select v-model="criteria.branchCode" :disabled="initialValuesLoading">
            <option value="">{{ isBranchScoped ? 'All assigned branches' : 'All branches' }}</option>
            <option v-for="branch in branchOptions" :key="branch.code" :value="branch.code">
              {{ branch.name }} ({{ branch.code }})
            </option>
          </select>
        </label>
        <label>
          Probable disbursement from
          <input v-model="criteria.probableDisburseDateFrom" type="date" />
        </label>
        <label>
          Probable disbursement to
          <input v-model="criteria.probableDisburseDateTo" type="date" />
        </label>
        <label>
          Proposal created from
          <input v-model="criteria.proposalCreateDateFrom" type="date" />
        </label>
        <label>
          Proposal created to
          <input v-model="criteria.proposalCreateDateTo" type="date" />
        </label>
        <button type="submit" :disabled="loading">{{ loading ? 'Searching…' : 'Search proposals' }}</button>
      </form>
    </section>

    <section class="loan-kpi-grid" aria-label="Portfolio summary">
      <article class="loan-kpi-card">
        <span>Total proposals</span>
        <strong>{{ proposals.length }}</strong>
        <small>Returned by the loan proposal API</small>
      </article>
      <article class="loan-kpi-card">
        <span>Approved</span>
        <strong>{{ approvedCount }}</strong>
        <small>{{ proposals.length ? Math.round(approvedCount / proposals.length * 100) : 0 }}% of proposals</small>
      </article>
      <article class="loan-kpi-card">
        <span>Risk score coverage</span>
        <strong>{{ assessedProposals.length }} / {{ proposals.length }}</strong>
        <small>Scores returned by the API</small>
      </article>
      <article class="loan-kpi-card">
        <span>Average risk score</span>
        <strong>{{ averageRisk ?? '—' }}<small v-if="averageRisk !== null" class="score-suffix"> / 100</small></strong>
        <small>Not returned by this API</small>
      </article>
      <article class="loan-kpi-card">
        <span>Requested amount</span>
        <strong class="amount-value">{{ formatCurrency(totalRequested) }}</strong>
        <small>Across returned proposals</small>
      </article>
    </section>

    <section class="loan-analysis-overview">
      <article class="loan-analysis-panel status-panel">
        <div class="loan-panel-heading">
          <div>
            <h2>Proposal status</h2>
            <p>Current stage across returned proposals</p>
          </div>
          <span class="loan-panel-count">{{ proposals.length }} total</span>
        </div>
        <div class="proposal-status-list">
          <div v-for="status in statusCounts" :key="status.label" class="proposal-status-row">
            <div class="proposal-status-label">
              <span :class="['status-dot', `status-dot-${statusClass(status.label)}`]" />
              <span>{{ status.label }}</span>
              <strong>{{ status.count }}</strong>
            </div>
            <div class="status-track" role="img" :aria-label="`${status.label}: ${status.percent}%`">
              <span :class="`status-bar-${statusClass(status.label)}`" :style="{ width: `${status.percent}%` }" />
            </div>
          </div>
        </div>
      </article>

      <article class="loan-analysis-panel loan-product-panel">
        <div class="loan-panel-heading">
          <div>
            <h2>Loan products</h2>
            <p>Returned proposals by product.</p>
          </div>
        </div>
        <div v-if="loanProductDistribution.length" class="loan-product-chart">
          <div
            class="loan-product-donut"
            :style="loanProductDonutStyle"
            role="img"
            :aria-label="`${totalLoanProductProposals} proposals across ${loanProductDistribution.length} loan products`"
          >
            <div class="loan-product-donut-center" aria-hidden="true">
              <strong>{{ totalLoanProductProposals }}</strong>
              <span>PROPOSALS</span>
            </div>
          </div>
          <ul class="loan-product-legend" aria-label="Proposal count by loan product">
            <li v-for="product in loanProductDistribution" :key="product.name">
              <span class="loan-product-swatch" :style="{ backgroundColor: product.color }" aria-hidden="true" />
              <span class="loan-product-name">{{ product.name }}</span>
              <strong>{{ product.count }} · {{ product.percent.toFixed(1) }}%</strong>
            </li>
          </ul>
        </div>
        <p v-else class="loan-product-empty">
            {{ searched ? 'No loan product details were returned.' : 'Search proposals to see loan product details.' }}
        </p>
      </article>
    </section>

    <section class="loan-analysis-panel proposal-table-panel">
      <div class="loan-panel-heading proposal-table-heading">
        <div>
          <h2>Recent proposals</h2>
          <p>Search and filter returned applications.</p>
        </div>
        <div class="proposal-table-filters">
          <label class="sr-only" for="proposal-search">Search proposals</label>
          <input id="proposal-search" v-model="searchQuery" type="search" placeholder="Search ID, borrower, product" />
          <label class="sr-only" for="proposal-status">Filter by status</label>
          <select id="proposal-status" v-model="statusFilter">
            <option>All statuses</option>
            <option v-for="status in statuses" :key="status">{{ status }}</option>
          </select>
        </div>
      </div>
      <div class="loan-table-scroll">
        <table class="loan-proposal-table">
          <thead>
            <tr>
              <th scope="col">Proposal ID</th>
              <th scope="col">Borrower</th>
              <th scope="col">Loan product</th>
              <th scope="col">Requested amount</th>
              <th scope="col">Submitted</th>
              <th scope="col">Risk score</th>
              <th scope="col">Status</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="loading && proposals.length > 0">
              <td colspan="7" class="proposal-empty-state">Refreshing proposals…</td>
            </tr>
            <tr v-for="proposal in visibleProposals" :key="`${proposal.id}-${proposal.submittedAt}`">
              <td class="proposal-id">{{ proposal.id }}</td>
              <td>{{ proposal.applicant }}</td>
              <td>{{ proposal.product }}</td>
              <td>{{ formatCurrency(proposal.requestedAmount) }}</td>
              <td>{{ formatDate(proposal.submittedAt) }}</td>
              <td>
                <span :class="['risk-score', `risk-score-${riskLabel(proposal.riskScore).toLowerCase().replace(' ', '-')}`]">
                  {{ proposal.riskScore ?? '—' }}<small v-if="proposal.riskScore !== null"> / 100</small>
                </span>
              </td>
              <td><span :class="['proposal-status-pill', `proposal-status-${statusClass(proposal.status)}`]">{{ proposal.status }}</span></td>
            </tr>
            <tr v-if="filteredProposals.length === 0">
              <td colspan="7" class="proposal-empty-state">
                {{ proposals.length ? 'No proposals match your search and status filter.' : searched ? 'No loan proposals were returned.' : 'Choose a date range and search to load proposals.' }}
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <nav v-if="filteredProposals.length > 0" class="proposal-pagination" aria-label="Recent proposals pages">
        <span class="proposal-pagination-summary" aria-live="polite">
          Showing {{ firstVisibleProposal }}–{{ lastVisibleProposal }} of {{ filteredProposals.length }}
        </span>
        <div class="proposal-pagination-controls">
          <button
            class="secondary-button proposal-page-button"
            type="button"
            :disabled="proposalsPage <= 1"
            @click="proposalsPage--"
          >
            Previous
          </button>
          <span class="proposal-pagination-current">Page {{ proposalsPage }} of {{ totalProposalPages }}</span>
          <button
            class="secondary-button proposal-page-button"
            type="button"
            :disabled="proposalsPage >= totalProposalPages"
            @click="proposalsPage++"
          >
            Next
          </button>
        </div>
      </nav>
      <p class="proposal-table-note">Proposal records are loaded from the loan proposal API. Risk assessment scores are not included in its response.</p>
    </section>
  </main>
</template>

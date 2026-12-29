import { useState, useEffect } from 'react'
import './App.css'

const API = 'http://localhost:5263'

type Candidate = {
  id: number
  name: string
  email: string
  age: number
  gender: string
  location: string
  education: string
  createdAt: string
  lastLoginAt: string | null
}

function App() {
  const [token, setToken] = useState(localStorage.getItem('token') || '')
  const [isRegister, setIsRegister] = useState(false)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [candidates, setCandidates] = useState<Candidate[]>([])
  const [total, setTotal] = useState(0)
  const [page, setPage] = useState(1)

  const [form, setForm] = useState({
  name: '', email: '', password: '', age: '22',
  gender: 'Female', location: '', education: 'BTech',
  tenantId: ''
})

  const [filters, setFilters] = useState({
    minAge: '', maxAge: '', gender: '',
    location: '', education: '', sortBy: 'createdAt',
    sortOrder: 'desc'
  })

  async function request(path: string, options: RequestInit = {}) {
    const response = await fetch(`${API}${path}`, {
      ...options,
      headers: {
        'Content-Type': 'application/json',
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
        ...options.headers
      }
    })

    const data = await response.json().catch(() => ({}))

    if (!response.ok) {
      throw new Error(data.message || data || `Request failed: ${response.status}`)
    }

    return data
  }

  async function authenticate(e: React.FormEvent) {
    e.preventDefault()
    setLoading(true)
    setError('')
    setSuccess('')

    try {
      if (isRegister) {
        await request('/api/auth/register', {
          method: 'POST',
          body: JSON.stringify({
            ...form,
            age: Number(form.age)
          })
        })

        setSuccess('Registration successful! Please log in.')
        setIsRegister(false)
      } else {
        const data = await request('/api/auth/login', {
          method: 'POST',
          body: JSON.stringify({
            email: form.email,
            password: form.password
          })
        })

        localStorage.setItem('token', data.token)
        setToken(data.token)
      }
    } catch (err: any) {
      setError(typeof err.message === 'string' ? err.message : 'Something went wrong')
    } finally {
      setLoading(false)
    }
  }

  async function searchCandidates(currentPage = 1) {
    setLoading(true)
    setError('')

    try {
      const params = new URLSearchParams({
        page: String(currentPage),
        pageSize: '10',
        sortBy: filters.sortBy,
        sortOrder: filters.sortOrder
      })

      if (filters.minAge) params.set('minAge', filters.minAge)
      if (filters.maxAge) params.set('maxAge', filters.maxAge)
      if (filters.gender) params.set('gender', filters.gender)
      if (filters.location) params.set('location', filters.location)
      if (filters.education) params.set('education', filters.education)

      const data = await request(`/api/candidates?${params}`)
      setCandidates(data.candidates)
      setTotal(data.totalCount)
      setPage(currentPage)
    } catch (err: any) {
      setError(err.message || 'Unable to load candidates')
      if (String(err.message).includes('401')) logout()
    } finally {
      setLoading(false)
    }
  }

  function logout() {
    localStorage.removeItem('token')
    setToken('')
    setCandidates([])
    setTotal(0)
  }

  useEffect(() => {
    if (token) searchCandidates(1)
  }, [token])

  if (!token) {
    return (
      <main className="auth-page">
        <section className="auth-card">
          <div className="brand-icon">CS</div>
          <h1>Candidate Search</h1>
          <p className="subtitle">Your recruitment workspace</p>

          <div className="auth-tabs">
            <button className={!isRegister ? 'active' : ''} onClick={() => {
              setIsRegister(false); setError(''); setSuccess('')
            }}>Login</button>
            <button className={isRegister ? 'active' : ''} onClick={() => {
              setIsRegister(true); setError(''); setSuccess('')
            }}>Register</button>
          </div>

          <form onSubmit={authenticate}>
            {isRegister && <>
              <label>Full name</label>
              <input required placeholder="Your name" value={form.name}
                onChange={e => setForm({...form, name: e.target.value})}/>

              <label>Age</label>
              <input required type="number" min="18" value={form.age}
                onChange={e => setForm({...form, age: e.target.value})}/>

              <label>Gender</label>
              <select value={form.gender}
                onChange={e => setForm({...form, gender: e.target.value})}>
                <option>Female</option><option>Male</option><option>Other</option>
              </select>

              <label>Location</label>
              <input placeholder="City or state" value={form.location}
                onChange={e => setForm({...form, location: e.target.value})}/>

              <label>Education</label>
              <input placeholder="e.g. BTech" value={form.education}
                onChange={e => setForm({...form, education: e.target.value})}/>
              <label>Organisation Code</label>
              <input
                required
                placeholder="e.g. company-a"
                value={form.tenantId}
                onChange={e => setForm({...form, tenantId: e.target.value})}
            />
            </>}

            <label>Email address</label>
            <input required type="email" placeholder="you@example.com"
              value={form.email}
              onChange={e => setForm({...form, email: e.target.value})}/>

            <label>Password</label>
            <input required type="password" minLength={8}
              placeholder="At least 8 characters" value={form.password}
              onChange={e => setForm({...form, password: e.target.value})}/>

            {error && <div className="alert error">{error}</div>}
            {success && <div className="alert success">{success}</div>}

            <button className="primary-btn" disabled={loading}>
              {loading ? 'Please wait...' : isRegister ? 'Create account' : 'Sign in'}
            </button>
          </form>

          <p className="auth-footer">Secure candidate discovery platform</p>
        </section>
      </main>
    )
  }

  return (
    <main className="dashboard">
      <header className="topbar">
        <div className="brand">
          <div className="brand-icon small">CS</div>
          <div><strong>Candidate Search</strong><span>Recruitment workspace</span></div>
        </div>
        <button className="logout-btn" onClick={logout}>Sign out ↗</button>
      </header>

      <section className="welcome">
        <div>
          <p className="eyebrow">TALENT DISCOVERY</p>
          <h1>Find the right candidates.</h1>
          <p>Search, filter and explore your candidate database.</p>
        </div>
        <div className="total-card">
          <span>Total matching candidates</span>
          <strong>{total}</strong>
        </div>
      </section>

      <section className="filter-card">
        <div className="section-heading">
          <div><h2>Search candidates</h2><p>Refine your search using the filters below.</p></div>
          <button className="reset-btn" onClick={() => {
            setFilters({minAge:'',maxAge:'',gender:'',location:'',education:'',sortBy:'createdAt',sortOrder:'desc'})
          }}>Reset filters</button>
        </div>

        <div className="filter-grid">
          <div><label>Minimum age</label><input type="number" placeholder="18" value={filters.minAge} onChange={e => setFilters({...filters,minAge:e.target.value})}/></div>
          <div><label>Maximum age</label><input type="number" placeholder="60" value={filters.maxAge} onChange={e => setFilters({...filters,maxAge:e.target.value})}/></div>
          <div><label>Gender</label><select value={filters.gender} onChange={e => setFilters({...filters,gender:e.target.value})}><option value="">All genders</option><option>Female</option><option>Male</option><option>Other</option></select></div>
          <div><label>Location</label><input placeholder="Search location" value={filters.location} onChange={e => setFilters({...filters,location:e.target.value})}/></div>
          <div><label>Education</label><input placeholder="BTech, MCA" value={filters.education} onChange={e => setFilters({...filters,education:e.target.value})}/></div>
          <div><label>Sort by</label><select value={filters.sortBy} onChange={e => setFilters({...filters,sortBy:e.target.value})}><option value="createdAt">Date created</option><option value="age">Age</option><option value="lastLoginAt">Last login</option></select></div>
          <div><label>Order</label><select value={filters.sortOrder} onChange={e => setFilters({...filters,sortOrder:e.target.value})}><option value="desc">Descending</option><option value="asc">Ascending</option></select></div>
        </div>

        <button className="primary-btn search-btn" onClick={() => searchCandidates(1)} disabled={loading}>
          {loading ? 'Searching...' : '⌕  Search candidates'}
        </button>
      </section>

      {error && <div className="alert error">{error}</div>}

      <section className="results-section">
        <div className="results-heading">
          <div><h2>Candidate directory</h2><p>{total} matching records</p></div>
          <span className="result-badge">{candidates.length} shown</span>
        </div>

        {candidates.length === 0 ? (
          <div className="empty-state"><div>⌕</div><h3>No candidates found</h3><p>Try changing your filters or register another candidate.</p></div>
        ) : (
          <div className="table-wrap">
            <table>
              <thead><tr><th>Candidate</th><th>Age</th><th>Gender</th><th>Location</th><th>Education</th><th>Joined</th></tr></thead>
              <tbody>
                {candidates.map(c => <tr key={c.id}>
                  <td><div className="candidate-name"><div className="avatar">{c.name.charAt(0).toUpperCase()}</div><div><strong>{c.name}</strong><small>{c.email}</small></div></div></td>
                  <td>{c.age}</td><td>{c.gender}</td><td>{c.location || '—'}</td><td>{c.education || '—'}</td><td>{new Date(c.createdAt).toLocaleDateString()}</td>
                </tr>)}
              </tbody>
            </table>
          </div>
        )}

        <div className="pagination">
          <span>Page {page} of {Math.max(1, Math.ceil(total / 10))}</span>
          <div>
            <button disabled={page <= 1 || loading} onClick={() => searchCandidates(page - 1)}>Previous</button>
            <button disabled={page >= Math.ceil(total / 10) || loading} onClick={() => searchCandidates(page + 1)}>Next</button>
          </div>
        </div>
      </section>
      <footer>Candidate Search · Secure recruitment platform</footer>
    </main>
  )
}

export default App
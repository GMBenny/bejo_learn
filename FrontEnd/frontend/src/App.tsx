import { useState } from 'react'
import { useIsAuthenticated, useMsal } from '@azure/msal-react'
import { isAuthConfigured, loginRequest } from './authConfig'

function App() {
  const { instance, accounts } = useMsal()
  const isAuthenticated = useIsAuthenticated()
  const [authError, setAuthError] = useState<string | null>(null)
  const account = accounts[0]
  const roles = Array.isArray(account?.idTokenClaims?.roles)
    ? account.idTokenClaims.roles
    : []
  const canCreateCourses = roles.includes('CourseCreate')
  const isSiteAdmin = roles.includes('SiteAdmin')

  const signIn = async () => {
    setAuthError(null)
    try {
      await instance.loginRedirect(loginRequest)
    } catch (error) {
      setAuthError(error instanceof Error ? error.message : 'Login kunne ikke startes.')
    }
  }

  const signOut = async () => {
    setAuthError(null)
    try {
      await instance.logoutRedirect()
    } catch (error) {
      setAuthError(error instanceof Error ? error.message : 'Logout kunne ikke startes.')
    }
  }

  return (
    <main className="min-h-screen bg-slate-950 text-slate-100">
      <header className="border-b border-slate-800">
        <div className="mx-auto flex max-w-6xl items-center justify-between px-6 py-5">
          <span className="text-xl font-semibold tracking-tight">Bejo Learn</span>
          {isAuthenticated && (
            <div className="flex items-center gap-4">
              <span className="hidden text-sm text-slate-400 sm:inline">
                {account?.username}
              </span>
              <button
                type="button"
                onClick={signOut}
                className="rounded-lg border border-slate-700 px-4 py-2 text-sm transition hover:border-slate-500"
              >
                Log ud
              </button>
            </div>
          )}
        </div>
      </header>

      <section className="mx-auto max-w-6xl px-6 py-16">
        {!isAuthenticated ? (
          <div className="flex min-h-[calc(100vh-205px)] items-center">
            <div className="max-w-2xl">
              <p className="mb-4 text-sm font-medium uppercase tracking-[0.2em] text-cyan-400">
                Din læringsplatform
              </p>
              <h1 className="text-4xl font-bold tracking-tight sm:text-6xl">
                Lær i dit eget tempo.
              </h1>
              <p className="mt-6 max-w-xl text-lg leading-8 text-slate-300">
                Log ind for at fortsætte til dine kurser, fremskridt og prøver.
              </p>

              <div className="mt-10">
              <button
                type="button"
                onClick={signIn}
                disabled={!isAuthConfigured}
                className="rounded-lg bg-cyan-400 px-5 py-3 font-semibold text-slate-950 transition hover:bg-cyan-300 disabled:cursor-not-allowed disabled:opacity-50"
              >
                Log ind eller opret konto
              </button>
              {!isAuthConfigured && (
                <p className="mt-3 text-sm text-amber-300">
                  Auth er ikke konfigureret endnu. Udfyld .env.local ud fra .env.example.
                </p>
              )}
              {authError && (
                <p className="mt-3 max-w-xl text-sm text-red-300">{authError}</p>
              )}
              </div>
            </div>
          </div>
        ) : (
          <div>
            <div className="mb-10">
              <p className="mb-3 text-sm font-medium uppercase tracking-[0.2em] text-cyan-400">
                Dit dashboard
              </p>
              <h1 className="text-4xl font-bold tracking-tight sm:text-5xl">
                Velkommen til Bejo Learn
              </h1>
              <p className="mt-4 text-lg text-slate-300">
                Herfra kan du finde kurser og følge din læring.
              </p>
            </div>

            <div className="mb-10 rounded-2xl border border-slate-800 bg-slate-900 p-6">
              <p className="text-sm text-slate-400">Logget ind som</p>
              <p className="mt-1 font-medium">{account?.username}</p>
              <div className="mt-4 flex flex-wrap gap-2">
                {roles.length > 0 ? (
                  roles.map((role) => (
                    <span
                      key={role}
                      className="rounded-full bg-cyan-400/10 px-3 py-1 text-xs font-medium text-cyan-300"
                    >
                      {role}
                    </span>
                  ))
                ) : (
                  <span className="text-sm text-slate-400">
                    Standardbruger
                  </span>
                )}
              </div>
            </div>

            <div className="grid gap-4 md:grid-cols-2">
              <DashboardCard
                title="Søg og tag kurser"
                description="Find publicerede kurser, og fortsæt hvor du slap."
              />
              <DashboardCard
                title="Mine fremskridt"
                description="Se dine gennemførte kurser og din progression."
              />
              {canCreateCourses && (
                <DashboardCard
                  title="Opret kursus"
                  description="Opret og indsend et nyt kursus til godkendelse."
                  accent
                />
              )}
              {isSiteAdmin && (
                <DashboardCard
                  title="Godkend kurser"
                  description="Gennemgå indsendte kurser og publicér dem."
                  accent
                />
              )}
            </div>

            {!canCreateCourses && !isSiteAdmin && (
              <p className="mt-8 text-sm text-slate-500">
                Du har endnu ingen ekstra roller. Du kan stadig tage kurser og
                følge din progression.
              </p>
            )}
          </div>
        )}
        {isAuthenticated && authError && (
          <p className="mt-6 text-sm text-red-300">{authError}</p>
        )}
      </section>
    </main>
  )
}

type DashboardCardProps = {
  title: string
  description: string
  accent?: boolean
}

function DashboardCard({ title, description, accent = false }: DashboardCardProps) {
  return (
    <div
      className={`rounded-2xl border p-6 ${
        accent
          ? 'border-cyan-400/40 bg-cyan-400/5'
          : 'border-slate-800 bg-slate-900'
      }`}
    >
      <h2 className="text-lg font-semibold">{title}</h2>
      <p className="mt-2 text-sm leading-6 text-slate-400">{description}</p>
    </div>
  )
}

export default App

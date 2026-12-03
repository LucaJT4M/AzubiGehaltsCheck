import { useAuth } from '../auth/UseAuth'


export function AccountPage() {
  const { user } = useAuth()

  return (
    <section className="check-page">
        <div>
            <h1>Mein Konto</h1>
            <p className="check-intro">Angemeldet als {user?.email}</p>
        </div>
        <div>
            <label>
                Wollen Sie Ihre E-Mail-Adresse bearbeiten?
                <div>
                <input type="email" name="email" />
                </div>
            </label>
        </div>
    </section>
  )
}
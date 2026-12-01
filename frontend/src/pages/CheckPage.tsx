import { useState, type ChangeEvent, type FormEvent } from 'react'

// Alle Werte als Text, weil Eingabefelder immer Text liefern.
// Umgewandelt in Zahlen wird erst beim Absenden.
type CheckFormData = {
  birthYear: string
  trainingType: string
  grossSalary: string
  livesWithParents: string
  commuteKm: string
}

const emptyForm: CheckFormData = {
  birthYear: '',
  trainingType: '',
  grossSalary: '',
  livesWithParents: '',
  commuteKm: '',
}

// Fragebogen für den Anspruch-Check
export function CheckPage() {
  const [formData, setFormData] = useState<CheckFormData>(emptyForm)

  // Eine Funktion für alle Felder: "name" des Feldes bestimmt, welcher Wert sich ändert
  function handleChange(event: ChangeEvent<HTMLInputElement | HTMLSelectElement>) {
    const { name, value } = event.target
    setFormData((previous) => ({ ...previous, [name]: value }))
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault() // verhindert, dass der Browser die Seite neu lädt
    console.log('Eingaben:', formData) // vorläufig – später Aufruf von POST /api/check
  }

  return (
    <section className="check-page">
      <h1>Anspruch prüfen</h1>
      <p className="check-intro">
        Beantworte fünf kurze Fragen. Wir speichern nichts, solange du nicht angemeldet bist.
      </p>

      <form className="check-form" onSubmit={handleSubmit}>
        <div className="form-field">
          <label htmlFor="birthYear">In welchem Jahr bist du geboren?</label>
          <input
            id="birthYear"
            name="birthYear"
            type="number"
            inputMode="numeric"
            min="1950"
            max="2015"
            placeholder="z. B. 2006"
            value={formData.birthYear}
            onChange={handleChange}
          />
          <span className="form-hint">Nur das Jahr – kein genaues Datum.</span>
        </div>

        <div className="form-field">
          <label htmlFor="trainingType">Welche Art von Ausbildung machst du?</label>
          <select
            id="trainingType"
            name="trainingType"
            value={formData.trainingType}
            onChange={handleChange}
          >
            <option value="">Bitte auswählen</option>
            <option value="InCompany">Betrieblich / dual (im Betrieb und in der Berufsschule)</option>
            <option value="SchoolBased">Schulisch (nur an einer Schule)</option>
          </select>
        </div>

        <div className="form-field">
          <label htmlFor="grossSalary">Wie hoch ist deine monatliche Bruttovergütung?</label>
          <input
            id="grossSalary"
            name="grossSalary"
            type="number"
            inputMode="decimal"
            min="0"
            step="0.01"
            placeholder="z. B. 950"
            value={formData.grossSalary}
            onChange={handleChange}
          />
          <span className="form-hint">In Euro, steht in deinem Ausbildungsvertrag.</span>
        </div>

        <fieldset className="form-field">
          <legend>Wohnst du bei deinen Eltern?</legend>
          <div className="radio-group">
            <label className="radio-option">
              <input
                type="radio"
                name="livesWithParents"
                value="yes"
                checked={formData.livesWithParents === 'yes'}
                onChange={handleChange}
              />
              Ja
            </label>
            <label className="radio-option">
              <input
                type="radio"
                name="livesWithParents"
                value="no"
                checked={formData.livesWithParents === 'no'}
                onChange={handleChange}
              />
              Nein
            </label>
          </div>
        </fieldset>

        <div className="form-field">
          <label htmlFor="commuteKm">Wie weit ist dein Arbeitsweg (einfache Strecke)?</label>
          <input
            id="commuteKm"
            name="commuteKm"
            type="number"
            inputMode="decimal"
            min="0"
            step="0.1"
            placeholder="z. B. 12"
            value={formData.commuteKm}
            onChange={handleChange}
          />
          <span className="form-hint">In Kilometern, von der Wohnung bis zum Betrieb.</span>
        </div>

        <button type="submit" className="button-primary">Prüfen</button>
      </form>
    </section>
  )
}
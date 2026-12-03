// Profil wie es das Backend liefert/erwartet (GET/PUT /api/profile); null = keine Angabe
export type Profile = {
  yearBorn: number | null
  trainingType: 'InCompany' | 'SchoolBased' | null
  grossSalary: number | null
  livesWithParents: boolean | null
  commuteKm: number | null
  previousQualification: boolean | null
  isMarried: boolean | null
  childrenInHousehold: boolean | null
}

// Im Formular ist alles Text; '' = keine Angabe, Ja/Nein als 'yes'/'no'
export type ProfileForm = Record<keyof Profile, string>

export type ProfileErrors = Partial<Record<keyof ProfileForm, string>>

export const emptyProfileForm: ProfileForm = {
  yearBorn: '',
  trainingType: '',
  grossSalary: '',
  livesWithParents: '',
  commuteKm: '',
  previousQualification: '',
  isMarried: '',
  childrenInHousehold: '',
}

const toText = (value: number | null) => (value === null ? '' : String(value))
const toYesNo = (value: boolean | null) => (value === null ? '' : value ? 'yes' : 'no')
const toNumber = (value: string) => (value === '' ? null : Number(value))
const toBool = (value: string) => (value === '' ? null : value === 'yes')

// Server → Formular
export function profileToForm(profile: Profile): ProfileForm {
  return {
    yearBorn: toText(profile.yearBorn),
    trainingType: profile.trainingType ?? '',
    grossSalary: toText(profile.grossSalary),
    livesWithParents: toYesNo(profile.livesWithParents),
    commuteKm: toText(profile.commuteKm),
    previousQualification: toYesNo(profile.previousQualification),
    isMarried: toYesNo(profile.isMarried),
    childrenInHousehold: toYesNo(profile.childrenInHousehold),
  }
}

// Formular → Server
export function formToProfile(form: ProfileForm): Profile {
  return {
    yearBorn: toNumber(form.yearBorn),
    trainingType: form.trainingType === '' ? null : (form.trainingType as Profile['trainingType']),
    grossSalary: toNumber(form.grossSalary),
    livesWithParents: toBool(form.livesWithParents),
    commuteKm: toNumber(form.commuteKm),
    previousQualification: toBool(form.previousQualification),
    isMarried: toBool(form.isMarried),
    childrenInHousehold: toBool(form.childrenInHousehold),
  }
}

const currentYear = new Date().getFullYear()

// Leere Felder sind erlaubt – nur ausgefüllte Felder werden geprüft
export function validateProfile(form: ProfileForm): ProfileErrors {
  const errors: ProfileErrors = {}

  if (form.yearBorn !== '') {
    const year = Number(form.yearBorn)
    if (!Number.isInteger(year) || year < currentYear - 70 || year > currentYear - 14) {
      errors.yearBorn = `Bitte ein Jahr zwischen ${currentYear - 70} und ${currentYear - 14} angeben.`
    }
  }

  if (form.grossSalary !== '') {
    const salary = Number(form.grossSalary)
    if (salary < 0 || salary > 10000) {
      errors.grossSalary = 'Bitte einen Betrag zwischen 0 und 10.000 € angeben.'
    }
  }

  if (form.commuteKm !== '') {
    const km = Number(form.commuteKm)
    if (km < 0 || km > 500) {
      errors.commuteKm = 'Bitte eine Strecke zwischen 0 und 500 km angeben.'
    }
  }

  return errors
}
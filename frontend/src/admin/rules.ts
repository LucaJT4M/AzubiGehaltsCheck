// Typen und Hilfsfunktionen für die Admin-Seite (Leistungen und Regeln).
// Die Namen der Felder und Operatoren entsprechen den Enums im Backend.

export type RuleField =
  | 'Age'
  | 'TrainingType'
  | 'GrossSalary'
  | 'LivesWithParents'
  | 'CommuteKm'
  | 'PreviousQualification'
  | 'IsMarried'
  | 'ChildrenInHousehold'

export type RuleOperator =
  | 'Equal'
  | 'NotEqual'
  | 'LessThan'
  | 'LessThanOrEqual'
  | 'GreaterThan'
  | 'GreaterThanOrEqual'

export type AdminRule = {
  id: number
  field: RuleField
  operator: RuleOperator
  value: string
}

export type AdminBenefit = {
  id: number
  name: string
  description: string
  applicationUrl: string
  source: string
  validFrom: string
  validUntil: string | null
  isActive: boolean
  rules: AdminRule[]
}

type FieldKind = 'number' | 'boolean' | 'trainingType'

type FieldInfo = { label: string; kind: FieldKind; unit?: string }

export const ruleFields: Record<RuleField, FieldInfo> = {
  Age: { label: 'Alter', kind: 'number', unit: 'Jahre' },
  TrainingType: { label: 'Ausbildungsart', kind: 'trainingType' },
  GrossSalary: { label: 'Bruttogehalt', kind: 'number', unit: '€' },
  LivesWithParents: { label: 'Wohnt bei den Eltern', kind: 'boolean' },
  CommuteKm: { label: 'Arbeitsweg', kind: 'number', unit: 'km' },
  PreviousQualification: { label: 'Hat schon eine Ausbildung', kind: 'boolean' },
  IsMarried: { label: 'Verheiratet', kind: 'boolean' },
  ChildrenInHousehold: { label: 'Kind im Haushalt', kind: 'boolean' },
}

export const ruleOperators: Record<RuleOperator, { label: string; symbol: string }> = {
  Equal: { label: 'ist gleich', symbol: '=' },
  NotEqual: { label: 'ist nicht', symbol: '≠' },
  LessThan: { label: 'kleiner als', symbol: '<' },
  LessThanOrEqual: { label: 'höchstens', symbol: '≤' },
  GreaterThan: { label: 'größer als', symbol: '>' },
  GreaterThanOrEqual: { label: 'mindestens', symbol: '≥' },
}

export const trainingTypeLabels: Record<string, string> = {
  InCompany: 'Betrieblich',
  SchoolBased: 'Schulisch',
}

// Ja/Nein- und Text-Felder kennen nur "gleich" und "ungleich" (wie RuleValueValidator im Backend)
export function allowedOperators(field: RuleField): RuleOperator[] {
  return ruleFields[field].kind === 'number'
    ? ['LessThan', 'LessThanOrEqual', 'Equal', 'NotEqual', 'GreaterThanOrEqual', 'GreaterThan']
    : ['Equal', 'NotEqual']
}

// Sinnvoller Startwert, wenn das Feld gewechselt wird
export function defaultValue(field: RuleField): string {
  const kind = ruleFields[field].kind
  if (kind === 'boolean') return 'true'
  if (kind === 'trainingType') return 'InCompany'
  return ''
}

// Lesbarer Wert, z. B. "325 €", "Ja", "Betrieblich"
export function formatValue(field: RuleField, value: string): string {
  const info = ruleFields[field]
  if (info.kind === 'boolean') return value.toLowerCase() === 'true' ? 'Ja' : 'Nein'
  if (info.kind === 'trainingType') return trainingTypeLabels[value] ?? value
  const number = Number(value)
  const formatted = Number.isFinite(number) ? new Intl.NumberFormat('de-DE').format(number) : value
  return info.unit ? `${formatted} ${info.unit}` : formatted
}

// Ganze Regel als kurzer Satz, z. B. "Alter < 25 Jahre"
export function describeRule(rule: Pick<AdminRule, 'field' | 'operator' | 'value'>): string {
  const info = ruleFields[rule.field]
  const value = formatValue(rule.field, rule.value)
  if (info.kind !== 'number') {
    return rule.operator === 'NotEqual' ? `${info.label}: nicht ${value}` : `${info.label}: ${value}`
  }
  return `${info.label} ${ruleOperators[rule.operator].symbol} ${value}`
}

// Prüft den Wert vor dem Senden; gibt eine Fehlermeldung oder null zurück
export function validateRuleValue(field: RuleField, value: string): string | null {
  const kind = ruleFields[field].kind
  if (kind !== 'number') return null
  if (value.trim() === '') return 'Bitte einen Wert eintragen.'
  const number = Number(value)
  if (!Number.isFinite(number)) return 'Bitte eine Zahl eintragen.'
  if (number < 0) return 'Der Wert darf nicht negativ sein.'
  return null
}

export type BenefitForm = {
  name: string
  description: string
  applicationUrl: string
  source: string
  validFrom: string
  validUntil: string
  isActive: boolean
}

export type BenefitFormErrors = Partial<Record<keyof BenefitForm, string>>

export const emptyBenefitForm: BenefitForm = {
  name: '',
  description: '',
  applicationUrl: '',
  source: '',
  validFrom: '',
  validUntil: '',
  isActive: true,
}

export function benefitToForm(benefit: AdminBenefit): BenefitForm {
  return {
    name: benefit.name,
    description: benefit.description,
    applicationUrl: benefit.applicationUrl,
    source: benefit.source,
    validFrom: benefit.validFrom,
    validUntil: benefit.validUntil ?? '',
    isActive: benefit.isActive,
  }
}

function isHttpUrl(value: string): boolean {
  try {
    const url = new URL(value)
    return url.protocol === 'https:' || url.protocol === 'http:'
  } catch {
    return false
  }
}

// Gleiche Grenzen wie BenefitPostDTO / BenefitUpdateDTO im Backend
export function validateBenefit(form: BenefitForm, isNew: boolean): BenefitFormErrors {
  const errors: BenefitFormErrors = {}
  if (!form.name.trim()) errors.name = 'Bitte einen Namen eintragen.'
  else if (form.name.length > 200) errors.name = 'Höchstens 200 Zeichen.'

  if (!form.description.trim()) errors.description = 'Bitte eine Beschreibung eintragen.'
  else if (form.description.length > 2000) errors.description = 'Höchstens 2000 Zeichen.'

  if (!isHttpUrl(form.applicationUrl)) errors.applicationUrl = 'Bitte einen Link mit https:// eintragen.'
  if (!isHttpUrl(form.source)) errors.source = 'Bitte einen Link mit https:// eintragen.'

  if (!isNew && !form.validFrom) errors.validFrom = 'Bitte ein Datum wählen.'
  if (form.validUntil && form.validFrom && form.validUntil < form.validFrom) {
    errors.validUntil = 'Darf nicht vor „Gültig ab“ liegen.'
  }
  return errors
}

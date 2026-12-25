import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'
import en from './locales/en/translation.json'
import es from './locales/es/translation.json'

const modeLanguage = import.meta.env.MODE
const browserLanguage = navigator.language.toLowerCase().startsWith('es') ? 'es' : 'en'
const initialLanguage = modeLanguage === 'en' || modeLanguage === 'es' ? modeLanguage : browserLanguage

document.documentElement.lang = initialLanguage

i18n.use(initReactI18next).init({
  resources: {
    en: { translation: en },
    es: { translation: es },
  },
  lng: initialLanguage,
  fallbackLng: 'en',
  supportedLngs: ['en', 'es'],
  interpolation: {
    escapeValue: false,
  },
})

i18n.on('languageChanged', (language) => {
  document.documentElement.lang = language
})

export default i18n

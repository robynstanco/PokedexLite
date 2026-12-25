import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import en from './locales/en/translation.json';
import es from './locales/es/translation.json';
import fr from './locales/fr/translation.json';
import de from './locales/de/translation.json';
import ja from './locales/ja/translation.json';

const modeLanguage = import.meta.env.MODE;
const supportedLanguages = ['en', 'es', 'fr', 'de', 'ja']
const browserLanguage = navigator.language.toLowerCase().split('-')[0];
const initialLanguage = supportedLanguages.includes(modeLanguage)
  ? modeLanguage
  : supportedLanguages.includes(browserLanguage)
    ? browserLanguage
    : 'en';

document.documentElement.lang = initialLanguage;

i18n.use(initReactI18next).init({
  resources: {
    en: { translation: en },
    es: { translation: es },
    fr: { translation: fr },
    de: { translation: de },
    ja: { translation: ja },
  },
  lng: initialLanguage,
  fallbackLng: 'en',
  supportedLngs: supportedLanguages,
  interpolation: {
    escapeValue: false,
  },
});

i18n.on('languageChanged', (language) => {
  document.documentElement.lang = language
});

export default i18n;

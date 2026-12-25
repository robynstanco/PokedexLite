import { useTranslation } from 'react-i18next'
import i18n from '../i18n'

function Footer() {
  const { t } = useTranslation()

  return (
    <footer>
      <label htmlFor="language-select">{t('language.label')}: </label>
      <select
        id="language-select"
        value={i18n.resolvedLanguage ?? 'en'}
        onChange={(event) => void i18n.changeLanguage(event.target.value)}
      >
        <option value="en">{t('language.english')}</option>
        <option value="es">{t('language.spanish')}</option>
        <option value="fr">{t('language.french')}</option>
        <option value="de">{t('language.german')}</option>
        <option value="ja">{t('language.japanese')}</option>
      </select>
    </footer>
  )
}

export default Footer

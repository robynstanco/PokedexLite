import { useTranslation } from 'react-i18next'

function Encounters() {
  const { t } = useTranslation()

  return <h1>{t('encounters.title')}</h1>
}

export default Encounters

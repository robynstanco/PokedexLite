import { useTranslation } from 'react-i18next'

function Berries() {
  const { t } = useTranslation()

  return <h1>{t('berries.title')}</h1>
}

export default Berries

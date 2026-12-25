import { useTranslation } from 'react-i18next'

function Location() {
  const { t } = useTranslation()

  return <h1>{t('location.title')}</h1>
}

export default Location

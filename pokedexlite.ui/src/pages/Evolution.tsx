import { useTranslation } from 'react-i18next'

function Evolution() {
  const { t } = useTranslation()

  return <h1>{t('evolution.title')}</h1>
}

export default Evolution

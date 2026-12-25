import { useTranslation } from 'react-i18next'

function Contests() {
  const { t } = useTranslation()

  return <h1>{t('contests.title')}</h1>
}

export default Contests

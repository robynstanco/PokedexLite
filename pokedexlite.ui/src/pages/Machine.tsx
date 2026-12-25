import { useTranslation } from 'react-i18next'

function Machine() {
  const { t } = useTranslation()

  return <h1>{t('machine.title')}</h1>
}

export default Machine

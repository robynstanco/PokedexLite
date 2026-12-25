import { useTranslation } from 'react-i18next'

function Items() {
  const { t } = useTranslation()

  return <h1>{t('items.title')}</h1>
}

export default Items

import { useTranslation } from 'react-i18next'

function Pokemon() {
  const { t } = useTranslation()

  return <h1>{t('pokemon.title')}</h1>
}

export default Pokemon

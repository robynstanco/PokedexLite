import { useTranslation } from 'react-i18next'

function Games() {
  const { t } = useTranslation()

  return <h1>{t('games.title')}</h1>
}

export default Games

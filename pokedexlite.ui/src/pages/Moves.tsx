import { useTranslation } from 'react-i18next'

function Moves() {
  const { t } = useTranslation()

  return <h1>{t('moves.title')}</h1>
}

export default Moves

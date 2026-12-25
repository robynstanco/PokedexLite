import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

/**
 * The NotFound component that displays a 404 error message and provides a link to return to the Pokemon page when users navigate to an undefined route.
 */
function NotFound() {
  const { t } = useTranslation();

  return (
    <main>
      <h1>404</h1>
      <p>{t('notFound.description')}</p>
      <Link to="/pokemon">{t('notFound.return')}</Link>
    </main>
  )
}

export default NotFound;

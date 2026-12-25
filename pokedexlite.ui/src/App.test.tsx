import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import App from './App';

vi.mock('react-i18next', () => ({
  useTranslation: () => ({
    t: (key: string) => key,
  }),
}));

vi.mock('./components/layout/navigation', () => ({
  default: () => <nav aria-label="Main navigation">Navigation</nav>,
}));

vi.mock('./components/layout/footer', () => ({
  default: () => <footer>Footer</footer>,
}));

vi.mock('./pages/Pokemon', () => ({
  default: () => <h1>Pokemon page</h1>,
}));

describe('App', () => {
  const renderApp = (initialEntry: string) =>
    render(
      <MemoryRouter initialEntries={[initialEntry]}>
        <App />
      </MemoryRouter>,
    )

  it('redirects the root route to the Pokemon page', () => {
    // Act
    renderApp('/');

    // Assert
    expect(screen.getByRole('heading', { name: 'Pokemon page' })).toBeInTheDocument();
  })

  it('renders the not-found page for an unknown route', () => {
    // Act
    renderApp('/unknown-route');

    // Assert
    expect(screen.getByRole('heading', { name: '404' })).toBeInTheDocument();
    expect(screen.getByText('notFound.description')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'notFound.return' })).toHaveAttribute('href', '/pokemon');
  })

  it('renders the shared navigation and footer', () => {
    // Act
    renderApp('/pokemon');

    // Assert
    expect(screen.getByRole('navigation', { name: 'Main navigation' })).toBeInTheDocument();
    expect(screen.getByRole('contentinfo')).toHaveTextContent('Footer');
  })
})
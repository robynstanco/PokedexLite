import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, useLocation } from 'react-router-dom';
import Navigation from './navigation';

vi.mock('react-i18next', () => ({
  useTranslation: () => ({ t: (key: string) => key }),
}));

const pages = [
  { path: '/pokemon', label: 'navigation.pokemon' },
  { path: '/berries', label: 'navigation.berries' },
  { path: '/contests', label: 'navigation.contests' },
  { path: '/encounters', label: 'navigation.encounters' },
  { path: '/evolution', label: 'navigation.evolution' },
  { path: '/games', label: 'navigation.games' },
  { path: '/items', label: 'navigation.items' },
  { path: '/location', label: 'navigation.location' },
  { path: '/machine', label: 'navigation.machine' },
  { path: '/moves', label: 'navigation.moves' },
];

function CurrentPath() {
  const location = useLocation();
  return <output data-testid="current-path">{location.pathname}</output>;
}

describe('Navigation', () => {
  it('renders translated page links using their configured paths', () => {
    // Arrange

    // Act
    render(
      <MemoryRouter>
        <Navigation pages={pages} />
      </MemoryRouter>,
    );

    // Assert
    expect(screen.getByRole('link', { name: 'navigation.pokemon' })).toHaveAttribute(
      'href',
      '/pokemon',
    );
    expect(screen.getByRole('link', { name: 'navigation.berries' })).toHaveAttribute(
      'href',
      '/berries',
    );
  });

  it.each(pages)('navigates to $path when its link is selected', async ({ path, label }) => {
    // Arrange
    const user = userEvent.setup();
    render(
      <MemoryRouter initialEntries={['/']}>
        <Navigation pages={pages} />
        <CurrentPath />
      </MemoryRouter>,
    );

    // Act
    await user.click(screen.getByRole('link', { name: label }));

    // Assert
    expect(screen.getByTestId('current-path')).toHaveTextContent(path);
  });
});

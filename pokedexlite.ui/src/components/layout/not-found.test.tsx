import { render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import NotFound from './not-found';

vi.mock('react-i18next', () => ({
  useTranslation: () => ({ t: (key: string) => key }),
}));

describe('NotFound', () => {
  it('shows the not-found message and a link back to the Pokémon page', () => {
    // Arrange
    render(
      <MemoryRouter>
        <NotFound />
      </MemoryRouter>,
    );

    // Act
    const heading = screen.getByRole('heading', { name: '404' });
    const description = screen.getByText('notFound.description');
    const returnLink = screen.getByRole('link', { name: 'notFound.return' });

    // Assert
    expect(heading).toBeInTheDocument();
    expect(description).toBeInTheDocument();
    expect(returnLink).toHaveAttribute('href', '/pokemon');
  });
});

import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import Footer from './footer';

const { changeLanguage } = vi.hoisted(() => ({ changeLanguage: vi.fn() }));

vi.mock('react-i18next', () => ({
  useTranslation: () => ({ t: (key: string) => key }),
}));

vi.mock('../../i18n', () => ({
  default: { resolvedLanguage: 'es', changeLanguage },
}));

describe('Footer', () => {
  it('shows the current language and all supported language options', () => {
    // Arrange
    render(<Footer />);

    // Act
    const languageSelect = screen.getByRole('combobox');

    // Assert
    expect(screen.getByRole('contentinfo')).toContainElement(languageSelect);
    expect(languageSelect).toHaveAccessibleName('language.label:');
    expect(screen.getByText('language.label:')).toHaveAttribute('data-slot', 'label');
    expect(languageSelect).toHaveValue('es');
    expect(screen.getAllByRole('option')).toHaveLength(5);
    expect(screen.getByRole('option', { name: 'language.english' })).toHaveValue('en');
    expect(screen.getByRole('option', { name: 'language.spanish' })).toHaveValue('es');
    expect(screen.getByRole('option', { name: 'language.french' })).toHaveValue('fr');
    expect(screen.getByRole('option', { name: 'language.german' })).toHaveValue('de');
    expect(screen.getByRole('option', { name: 'language.japanese' })).toHaveValue('ja');
  });

  it('requests a language change when the user selects another language', async () => {
    // Arrange
    const user = userEvent.setup();
    render(<Footer />);
    const languageSelect = screen.getByRole('combobox');

    // Act
    await user.selectOptions(languageSelect, 'fr');

    // Assert
    expect(changeLanguage).toHaveBeenCalledTimes(1);
    expect(changeLanguage).toHaveBeenCalledWith('fr');
  });
});

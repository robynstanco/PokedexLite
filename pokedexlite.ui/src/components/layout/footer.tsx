import { useTranslation } from 'react-i18next';
import i18n from '../../i18n';
import { Label } from '@/components/ui/label';
import { NativeSelect, NativeSelectOption } from '@/components/ui/native-select';

/**
 * The footer component that displays the language selection dropdown and allows users to change the application's language.
 */
function Footer() {
  const { t } = useTranslation();

  return (
    <footer>
      <Label htmlFor="language-select">{t('language.label')}: </Label>
      <NativeSelect
        id="language-select"
        value={i18n.resolvedLanguage ?? 'en'}
        onChange={(event) => void i18n.changeLanguage(event.target.value)}
      >
        <NativeSelectOption value="en">{t('language.english')}</NativeSelectOption>
        <NativeSelectOption value="es">{t('language.spanish')}</NativeSelectOption>
        <NativeSelectOption value="fr">{t('language.french')}</NativeSelectOption>
        <NativeSelectOption value="de">{t('language.german')}</NativeSelectOption>
        <NativeSelectOption value="ja">{t('language.japanese')}</NativeSelectOption>
      </NativeSelect>
    </footer>
  )
}

export default Footer;

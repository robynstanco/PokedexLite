import { Link, Route, Routes } from 'react-router-dom'
import {
  NavigationMenu,
  NavigationMenuItem,
  NavigationMenuLink,
  NavigationMenuList,
} from '@/components/ui/navigation-menu'
import Pokemon from './pages/Pokemon'
import i18n from './i18n'
import { useTranslation } from 'react-i18next'
import './App.css'

function App() {
  const { t } = useTranslation()

  return (
    <>
      <NavigationMenu>
        <NavigationMenuList>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/pokemon" />}>
                {t('navigation.pokemon')}
             </NavigationMenuLink>
          </NavigationMenuItem>
        </NavigationMenuList>
      </NavigationMenu>
      <Routes>
        <Route path="/pokemon" element={<Pokemon />} />
      </Routes>
      <footer>
        <label htmlFor="language-select">{t('language.label')}: </label>
        <select
          id="language-select"
          value={i18n.resolvedLanguage ?? 'en'}
          onChange={(event) => void i18n.changeLanguage(event.target.value)}
        >
          <option value="en">{t('language.english')}</option>
          <option value="es">{t('language.spanish')}</option>
        </select>
      </footer>
    </>
  )
}

export default App

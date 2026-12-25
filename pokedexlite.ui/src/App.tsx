import { Link, Route, Routes } from 'react-router-dom'
import {
  NavigationMenu,
  NavigationMenuItem,
  NavigationMenuLink,
  NavigationMenuList,
} from '@/components/navigation-menu'
import Pokemon from './pages/Pokemon'
import Berries from './pages/Berries'
import Contests from './pages/Contests'
import Encounters from './pages/Encounters'
import Evolution from './pages/Evolution'
import Games from './pages/Games'
import Items from './pages/Items'
import Location from './pages/Location'
import Machine from './pages/Machine'
import Moves from './pages/Moves'
import Footer from './components/Footer'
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
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/berries" />}>
              {t('navigation.berries')}
            </NavigationMenuLink>
          </NavigationMenuItem>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/contests" />}>
              {t('navigation.contests')}
            </NavigationMenuLink>
          </NavigationMenuItem>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/encounters" />}>
              {t('navigation.encounters')}
            </NavigationMenuLink>
          </NavigationMenuItem>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/evolution" />}>
              {t('navigation.evolution')}
            </NavigationMenuLink>
          </NavigationMenuItem>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/games" />}>
              {t('navigation.games')}
            </NavigationMenuLink>
          </NavigationMenuItem>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/items" />}>
              {t('navigation.items')}
            </NavigationMenuLink>
          </NavigationMenuItem>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/location" />}>
              {t('navigation.location')}
            </NavigationMenuLink>
          </NavigationMenuItem>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/machine" />}>
              {t('navigation.machine')}
            </NavigationMenuLink>
          </NavigationMenuItem>
          <NavigationMenuItem>
            <NavigationMenuLink render={<Link to="/moves" />}>
              {t('navigation.moves')}
            </NavigationMenuLink>
          </NavigationMenuItem>
        </NavigationMenuList>
      </NavigationMenu>
      <Routes>
        <Route path="/pokemon" element={<Pokemon />} />
        <Route path="/berries" element={<Berries />} />
        <Route path="/contests" element={<Contests />} />
        <Route path="/encounters" element={<Encounters />} />
        <Route path="/evolution" element={<Evolution />} />
        <Route path="/games" element={<Games />} />
        <Route path="/items" element={<Items />} />
        <Route path="/location" element={<Location />} />
        <Route path="/machine" element={<Machine />} />
        <Route path="/moves" element={<Moves />} />
      </Routes>
      <Footer />
    </>
  )
}

export default App

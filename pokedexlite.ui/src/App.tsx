import { Navigate, Route, Routes } from 'react-router-dom';
import Navigation from './components/layout/navigation';
import NotFound from './components/layout/not-found';
import Pokemon from './pages/Pokemon';
import Berries from './pages/Berries';
import Contests from './pages/Contests';
import Encounters from './pages/Encounters';
import Evolution from './pages/Evolution';
import Games from './pages/Games';
import Items from './pages/Items';
import Location from './pages/Location';
import Machine from './pages/Machine';
import Moves from './pages/Moves';
import Footer from './components/layout/footer';
import './App.css';

/// Define the pages for the navigation menu with their respective paths, labels, and components.
const pages = [
  { path: '/pokemon', label: 'navigation.pokemon', component: Pokemon },
  { path: '/berries', label: 'navigation.berries', component: Berries },
  { path: '/contests', label: 'navigation.contests', component: Contests },
  { path: '/encounters', label: 'navigation.encounters', component: Encounters },
  { path: '/evolution', label: 'navigation.evolution', component: Evolution },
  { path: '/games', label: 'navigation.games', component: Games },
  { path: '/items', label: 'navigation.items', component: Items },
  { path: '/location', label: 'navigation.location', component: Location },
  { path: '/machine', label: 'navigation.machine', component: Machine },
  { path: '/moves', label: 'navigation.moves', component: Moves },
];

/**
 * The main application component that sets up the routing and layout for the Pokédex Lite application.
 * 
 * @returns The rendered application component.
 */
function App() {
  return (
    <div className="flex min-h-screen flex-col">
      <Navigation pages={pages} />
      <div className="flex-1">
        <Routes>
          {/* Redirect the root path to the default page (Pokemon). */}
          <Route path="/" element={<Navigate to="/pokemon" replace />} />

          {/* Dynamically create routes for each page defined in the `pages` array. */}
          {pages.map(({ path, component: Page }) => (
            <Route key={path} path={path} element={<Page />} />
          ))}

          {/* Catch-all route for undefined paths, rendering the NotFound component. */}
          <Route path="*" element={<NotFound />} />
        </Routes>
      </div>
      <Footer />
    </div>
  )
}

export default App;

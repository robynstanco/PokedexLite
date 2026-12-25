import { Route, Routes } from 'react-router-dom'
import Navigation from './components/layout/navigation'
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
import Footer from './components/layout/footer'
import './App.css'

function App() {
  return (
    <div className="flex min-h-screen flex-col">
      <Navigation />
      <div className="flex-1">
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
      </div>
      <Footer />
    </div>
  )
}

export default App

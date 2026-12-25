import { Route, Routes } from 'react-router-dom'
import Navigation from './components/navigation'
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
import Footer from './components/footer'
import './App.css'

function App() {
  return (
    <>
      <Navigation />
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

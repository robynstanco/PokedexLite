import { Link, Route, Routes } from 'react-router-dom'
import Pokemon from './pages/Pokemon'
import './App.css'

function App() {
  return (
    <>
      <nav>
        <Link to="/pokemon">Pokémon</Link>
      </nav>
      <Routes>
        <Route path="/pokemon" element={<Pokemon />} />
      </Routes>
    </>
  )
}

export default App

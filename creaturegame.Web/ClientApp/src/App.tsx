import { Routes, Route } from 'react-router-dom';
import { TitleScreen } from './pages/TitleScreen';
import { ModeSelect } from './pages/ModeSelect';
import { StoryIntro } from './pages/StoryIntro';
import { StarterSelection } from './pages/StarterSelection';
import { BattleScreen } from './pages/BattleScreen';
import { SettingsScreen } from './pages/SettingsScreen';

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<TitleScreen />} />
      <Route path="/new" element={<ModeSelect />} />
      <Route path="/story" element={<StoryIntro />} />
      <Route path="/select" element={<StarterSelection />} />
      <Route path="/battle" element={<BattleScreen />} />
      <Route path="/settings" element={<SettingsScreen />} />
    </Routes>
  );
}

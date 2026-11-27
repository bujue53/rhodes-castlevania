"""Validate the public v0.7.0 downloads before upload."""
import hashlib, pathlib, unittest, zipfile
ROOT=pathlib.Path(__file__).resolve().parents[1]
OUT=ROOT/'Deliverables'
class Downloads(unittest.TestCase):
    def test_windows_installer_is_an_executable(self):
        path=OUT/'RhodesCastlevania-0.7.0-Windows-Setup.exe'
        self.assertTrue(path.is_file(), 'Windows installer not built')
        self.assertEqual(path.read_bytes()[:2],b'MZ')
        self.assertGreater(path.stat().st_size,1000000)
    def test_portable_bundle_contains_the_game_and_playing_guide(self):
        with zipfile.ZipFile(OUT/'RhodesCastlevania-0.7.0-Windows-Portable.zip') as z:
            self.assertIsNone(z.testzip())
            names=z.namelist()
            for name in ['RhodesCastlevania.exe','UnityPlayer.dll','RhodesCastlevania_Data/globalgamemanagers','PLAYING.txt','SpineRuntime-LICENSE.txt']:
                self.assertIn('RhodesCastlevania/'+name,names)
            data=z.read('RhodesCastlevania/RhodesCastlevania_Data/Managed/Assembly-CSharp.dll')
            self.assertEqual(hashlib.sha256(data).digest(),hashlib.sha256((ROOT/'Builds/Windows/RhodesCastlevania_Data/Managed/Assembly-CSharp.dll').read_bytes()).digest())
    def test_playing_instructions_cover_roster_and_main_controls(self):
        text=(ROOT/'docs/PLAYING.md').read_text('utf-8')
        for term in ['煌','黑','刻俄柏','Ctrl','Shift','Space','Q','E','ZIP']:
            self.assertIn(term.casefold(),text.casefold())
    def test_release_checksums_match_every_download(self):
        lines=(OUT/'SHA256SUMS.txt').read_text('utf-8').splitlines()
        self.assertEqual(len(lines),4)
        for line in lines:
            digest,name=line.split('  ',1)
            self.assertEqual(hashlib.sha256((OUT/name).read_bytes()).hexdigest(),digest)
if __name__=='__main__':unittest.main(verbosity=2)

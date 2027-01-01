"""Run from the campus project with python Tools/TrackLetters.py ."""
from pathlib import Path
import sys
import Letterforms as model

out=Path(sys.argv[1])/'Assets/Editor/SiteData/TrackLetters.bytes'
with out.open('wb') as model.stream:
    for ch in '更快高强团结':
        glyph=model.fit(model.text(ch),.889,.925)
        # A pale metal return follows the strokes and remains open in the counters.
        model.piece(glyph.buffer(.033,quad_segs=4),.048,.006)
        model.piece(glyph,.018,.004)

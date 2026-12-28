"""Convert only the piano staves of the supplied three-staff Opus PDF.
Usage: python tools/convert_presley.py INPUT.pdf OUTPUT.musicxml
The separate vocal staff and guitar diagrams are intentionally excluded.
"""
import sys
import json
import xml.etree.ElementTree as ET
from pathlib import Path
import pdfplumber


def extract(path):
    measures = []
    for page_index, page in enumerate(pdfplumber.open(path).pages):
        ys = sorted(set(round(line['top'], 2) for line in page.lines
                        if line['width'] > 200 and line['height'] < .01))
        assert len(ys) % 15 == 0
        chars = [dict(c, x=c['matrix'][4], y=page.height-c['matrix'][5])
                 for c in page.chars if 'Opus' in c['fontname']]
        for system in range(len(ys)//15):
            right_top = ys[system*15+5]
            left_top = ys[system*15+10]
            gap = (ys[system*15+9]-right_top)/4
            start = min(l['x0'] for l in page.lines if abs(l['top']-right_top)<.02 and l['width']>200)
            bars = sorted(set([round(start, 3)] + [round(l['x0'], 3) for l in page.lines
                if l['width']<.01 and abs(l['top']-right_top)<.1 and l['height']>50]))
            bars = [x for i,x in enumerate(bars) if i==len(bars)-1 or bars[i+1]-x>3]
            for x0,x1 in zip(bars,bars[1:]):
                if x1-x0 < 6: continue  # Final thick/double barline, not an empty measure.
                events = []
                right_slots = []
                for staff,top in ((1,right_top),(2,left_top)):
                    local = [c for c in chars if x0<c['x']<x1 and top-18<c['y']<top+45]
                    symbols = sorted([c for c in local if 'OpusStd' in c['fontname'] and c['text'] in ('œ','˙','w','‰')], key=lambda c:c['x'])
                    columns = []
                    for c in symbols:
                        if not columns or abs(c['x']-columns[-1][0]['x'])>.2: columns.append([])
                        columns[-1].append(c)
                    if staff==1:
                        assert len(columns)==12, (len(measures)+1,len(columns))
                        right_slots = [column[0]['x'] for column in columns]
                    accidentals = {}
                    for column_index,column in enumerate(columns):
                        slot = column_index if staff==1 else min(range(12),key=lambda i:abs(right_slots[i]-column[0]['x']))
                        assert staff==1 or abs(right_slots[slot]-column[0]['x'])<2.5
                        for c in column:
                            if c['text']=='‰': continue
                            step_number = (30 if staff==1 else 18)+round((top+gap*4-c['y'])/(gap/2))
                            octave,degree = divmod(step_number,7)
                            step = 'CDEFGAB'[degree]
                            alter = 1 if step in ('F','C') else 0
                            signs = [a for a in local if a['text']=='#' and 0<c['x']-a['x']<10 and abs(a['y']-c['y'])<.1]
                            if signs: accidentals[step_number]=1
                            alter = accidentals.get(step_number,alter)
                            duration = .5 if c['text']=='œ' else 3 if c['text']=='˙' else 6
                            if staff==2:
                                assert any(a['text']=='™' and 8<a['x']-c['x']<14 and abs(a['y']-c['y'])<gap*.6 for a in local), (len(measures)+1,c)
                            assert (staff==1 and duration==.5) or (staff==2 and duration in (3,6))
                            assert slot*.5+duration<=6
                            events.append(dict(staff=staff,beat=slot*.5,duration=duration,step=step,octave=octave,alter=alter))
                measures.append(dict(number=len(measures)+1,page=page_index+1,events=events))
    assert len(measures)==23
    return measures


def write_xml(measures,path):
    def add(parent,tag,text=None,**attrs):
        result=ET.SubElement(parent,tag,attrs)
        if text is not None: result.text=str(text)
        return result
    root=ET.Element('score-partwise',version='4.0')
    add(add(root,'work'),'work-title',"Can't Help Falling in Love — Elvis Presley (fortepian)")
    add(add(root,'identification'),'source','User-provided PDF, SheetMusic-Free.com; piano staves only; separate vocal part excluded')
    add(add(add(root,'part-list'),'score-part',id='P1'),'part-name','Piano')
    part=add(root,'part',id='P1')
    for m in measures:
        measure=add(part,'measure',number=str(m['number']))
        if m['number']==1:
            attrs=add(measure,'attributes'); add(attrs,'divisions',2)
            add(add(attrs,'key'),'fifths',2)
            time=add(attrs,'time'); add(time,'beats',12); add(time,'beat-type',8)
            add(attrs,'staves',2)
            for staff,sign,line in ((1,'G',2),(2,'F',4)):
                clef=add(attrs,'clef',number=str(staff)); add(clef,'sign',sign); add(clef,'line',line)
            add(add(measure,'direction'),'sound',tempo='90')
        cursor=0
        for e in sorted(m['events'],key=lambda e:(e['staff'],e['beat'],e['octave'],e['step'])):
            delta=e['beat']-cursor
            if delta: add(add(measure,'forward' if delta>0 else 'backup'),'duration',int(abs(delta)*2))
            note=add(measure,'note'); pitch=add(note,'pitch')
            add(pitch,'step',e['step'])
            if e['alter']: add(pitch,'alter',e['alter'])
            add(pitch,'octave',e['octave']); add(note,'duration',int(e['duration']*2))
            add(note,'voice',str(e['staff']*100+e['octave']*7+'CDEFGAB'.index(e['step'])))
            add(note,'type',{.5:'eighth',3:'half',6:'whole'}[e['duration']])
            if e['duration'] in (3,6): add(note,'dot')
            add(note,'staff',e['staff'])
            cursor=e['beat']+e['duration']
    ET.indent(root)
    ET.ElementTree(root).write(path,encoding='utf-8',xml_declaration=True)


if __name__=='__main__':
    result=extract(sys.argv[1])
    write_xml(result,sys.argv[2])
    Path('tmp/pdfs/presley-audit.json').write_text(json.dumps(result,indent=2))
    for m in result:
        print(m['number'], ' | '.join(' '.join(f"{e['step']}{'#' if e['alter'] else ''}{e['octave']}@{e['beat']}:{e['duration']}" for e in m['events'] if e['staff']==s) for s in (1,2)))
    print('Notes:',sum(len(m['events']) for m in result))

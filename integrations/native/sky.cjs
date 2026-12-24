'use strict';
// Use the exact artwork, clocks and depth transitions of the fullscreen theme.
// Only compile the self-contained landscape renderer, never its plugin host.
const fs = require('fs');
const path = require('path');
const theme = path.resolve(__dirname, '../playnite');
function build() {
    const sky = require('../playnite/cosmos.cjs')(false);
    const xaml = sky.replace('<Grid ', '<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" IsHitTestVisible="False" ');
    const source = fs.readFileSync(path.join(theme,'Orbit120.cs'),'utf8');
    const start = source.indexOf('internal static class Orbit120 {');
    const end = source.indexOf('internal static int Check(', start);
    if (start<0 || end<0 || !['LumaDepth155A0','LumaDepth155B2','LumaFade155','LumaMove155','LumaPlasma151'].every(key=>xaml.includes(key)))
        throw Error('ClassicSky: invalid shared scene or renderer');
    const legacy = 'using System;\nusing System.Windows;\nusing System.Windows.Media;\nusing System.Windows.Media.Imaging;\n'+
        source.slice(start,end).replace('class Orbit120 {','class ClassicLegacy {')+'}\n';
    if (/Playnite\.|Registry|Write\(/.test(legacy)) throw Error('ClassicSky: landscape must remain pure');
    return {xaml, legacy};
}
module.exports = build;
if (require.main === module) {
    const {xaml, legacy} = build();
    if (!process.argv[2] || !process.argv[3]) throw Error('Specify ClassicSky.xaml and ClassicLegacy.cs output paths.');
    fs.writeFileSync(process.argv[2], xaml, 'utf8');
    fs.writeFileSync(process.argv[3], legacy, 'utf8');
}

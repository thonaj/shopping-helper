const msgs = [
  'Orange / Various - $19.62',
  'Awesome Oxygen Orange All Purpo - $13.96',
  'Zep Big Orange Heavy Duty Liquid  - $396.99',
  'Kool-Aid Unsweetened Drink Mix Or - $13.61'
];
const regex = /^(.+?)\s*-\s*\$?([\d.]+)/;
for (const msg of msgs) {
  const m = msg.match(regex);
  console.log(msg, '=>', m ? {name: m[1].trim(), price: m[2]} : 'NO MATCH');
}

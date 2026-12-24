import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-size-guide',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <main class="size-guide">
      <a class="back-link" routerLink="/">← Back to Near Fashion</a>
      <header class="page-heading">
        <small>FIT & SIZING</small>
        <h1>Size guide</h1>
        <p>Use these body measurements as a starting point. For the best fit, compare them with the measurements listed on each product.</p>
      </header>

      <section class="guide-section" aria-labelledby="women-sizes">
        <div class="section-heading"><h2 id="women-sizes">Women</h2><span>Body measurements · cm</span></div>
        <div class="table-wrap"><table><thead><tr><th>Size</th><th>US</th><th>Bust</th><th>Waist</th><th>Hips</th></tr></thead><tbody>
          <tr><th>XS</th><td>0–2</td><td>81–86</td><td>61–66</td><td>86–91</td></tr>
          <tr><th>S</th><td>4–6</td><td>86–91</td><td>66–71</td><td>91–97</td></tr>
          <tr><th>M</th><td>8–10</td><td>91–97</td><td>71–76</td><td>97–102</td></tr>
          <tr><th>L</th><td>12–14</td><td>97–104</td><td>76–84</td><td>102–109</td></tr>
          <tr><th>XL</th><td>16–18</td><td>104–112</td><td>84–94</td><td>109–119</td></tr>
        </tbody></table></div>
      </section>

      <section class="guide-section" aria-labelledby="men-sizes">
        <div class="section-heading"><h2 id="men-sizes">Men</h2><span>Body measurements · cm</span></div>
        <div class="table-wrap"><table><thead><tr><th>Size</th><th>Chest</th><th>Waist</th><th>Hips</th></tr></thead><tbody>
          <tr><th>S</th><td>89–97</td><td>74–81</td><td>89–97</td></tr>
          <tr><th>M</th><td>97–104</td><td>81–89</td><td>97–104</td></tr>
          <tr><th>L</th><td>104–112</td><td>89–97</td><td>104–112</td></tr>
          <tr><th>XL</th><td>112–122</td><td>97–107</td><td>112–122</td></tr>
          <tr><th>XXL</th><td>122–132</td><td>107–117</td><td>122–132</td></tr>
        </tbody></table></div>
      </section>

      <aside class="measure-note"><strong>How to measure</strong><p>Keep the tape measure level and comfortably close to the body. Measure the fullest part of the bust or chest, the narrowest part of the waist, and the fullest part of the hips.</p></aside>
    </main>
  `,
  styles: [`
    :host{display:block;color:var(--text-strong,#211b17);font-family:Inter,Arial,sans-serif}
    .size-guide{width:min(920px,calc(100% - 40px));min-height:65vh;margin:0 auto;padding:38px 0 72px}
    .back-link{color:var(--text-muted,#73695e);text-decoration:none;font-size:12px}
    .page-heading{padding:34px 0 22px}.page-heading small{color:var(--text-muted,#73695e);font-size:11px;font-weight:700;letter-spacing:.18em}
    h1,h2{font-family:Fraunces,Georgia,serif}.page-heading h1{margin:8px 0;font-size:clamp(38px,6vw,58px);line-height:1.06}
    .page-heading p,.measure-note p{max-width:65ch;color:var(--text-muted,#73695e);font-size:14px;line-height:1.7}
    .guide-section{margin-top:30px}.section-heading{display:flex;align-items:baseline;justify-content:space-between;gap:12px;margin-bottom:10px}
    .section-heading h2{margin:0;font-size:25px}.section-heading span{color:var(--text-muted,#73695e);font-size:12px}
    .table-wrap{overflow-x:auto;border:1px solid var(--border,#e1d6c8);background:var(--surface,#fff)}
    table{width:100%;border-collapse:collapse;text-align:start;white-space:nowrap}th,td{padding:13px 16px;border-bottom:1px solid var(--border,#e1d6c8);font-size:13px}thead th{background:var(--surface-2,#f1e8dc);font-size:11px;letter-spacing:.08em;text-transform:uppercase}tbody tr:last-child th,tbody tr:last-child td{border-bottom:0}tbody th{font-weight:700}
    .measure-note{margin-top:28px;padding:18px 20px;border-inline-start:3px solid var(--wine,#7a1e2b);background:var(--surface-2,#f1e8dc)}.measure-note strong{font-size:14px}.measure-note p{margin:6px 0 0}
    @media(max-width:600px){.size-guide{width:calc(100% - 28px);padding-top:24px}.page-heading{padding-top:26px}.section-heading h2{font-size:22px}th,td{padding:11px 12px}}
  `]
})
export class SizeGuideComponent {}

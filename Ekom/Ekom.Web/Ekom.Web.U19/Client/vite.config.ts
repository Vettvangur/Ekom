import { createViteConfig } from '../../Ekom.Web.U17/Client/vite.config';

const config = createViteConfig('../../Ekom.Web.U17/Client/src', '../App_Plugins/Ekom/dist');
config.build.lib.entry.manifests = 'src/manifests.ts';
export default config;
